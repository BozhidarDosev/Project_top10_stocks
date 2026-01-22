// Project: Project | Student: Божидар Бисеров Досев | FN: f113085
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Project.Controls;
using Project.Models;
using Project.Services;

using WinFormsTimer = System.Windows.Forms.Timer;

namespace Project
{
    public partial class Form1 : Form
    {
        private DataGridView _grid;
        private ChartPanel _chart;
        private RichTextBox _summary;
        private TickerPanel _ticker;

        private WinFormsTimer _refreshTimer;
        private WinFormsTimer _animTimer;

        private FinnhubClient _client;
        private CancellationTokenSource _cts;

        // Symbols universe (local sort by market cap -> top 10)
        // Note: Finnhub sometimes prefers BRK.B instead of BRK-B.
        private readonly string[] _symbols =
        {
            "AAPL","MSFT","NVDA","AMZN","GOOGL","META","TSLA","BRK.B","AVGO","JPM","LLY","V","WMT","MA","XOM"
        };

        // Cache market caps (profile2) - refresh rarely
        private readonly Dictionary<string, double> _marketCaps =
            new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        // Price history for chart
        private readonly Dictionary<string, Queue<double>> _priceHistory =
            new Dictionary<string, Queue<double>>(StringComparer.OrdinalIgnoreCase);

        private const int HistorySize = 60;

        public Form1()
        {
            InitializeComponent();

            _cts = new CancellationTokenSource();

            BuildUi();
            InitClient();
            InitTimers();

            this.Load += async (s, e) =>
            {
                _animTimer.Start();

                // Load market caps once at start (faster, avoids rate limit)
                await SafeLoadMarketCapsAsync();

                // First refresh immediately
                await SafeRefreshAsync();

                // Then periodic refresh
                _refreshTimer.Start();
            };

            this.FormClosing += (s, e) =>
            {
                try { _cts.Cancel(); } catch { }
                try { _refreshTimer.Stop(); } catch { }
                try { _animTimer.Stop(); } catch { }
            };
        }

        private void InitClient()
        {
            string token = ConfigurationManager.AppSettings["FinnhubToken"];
            if (string.IsNullOrWhiteSpace(token))
            {
                MessageBox.Show("Липсва FinnhubToken в App.config!", "Config", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            _client = new FinnhubClient(new HttpClient(), token ?? "");
        }

        private void InitTimers()
        {
            _refreshTimer = new WinFormsTimer();
            _refreshTimer.Interval = 180000; // 3mins to be safe with free limits
            _refreshTimer.Tick += async (s, e) => await SafeRefreshAsync();

            _animTimer = new WinFormsTimer();
            _animTimer.Interval = 25; // ticker animation
            _animTimer.Tick += (s, e) =>
            {
                if (_ticker != null) _ticker.Step(2f);
            };
        }

        private void BuildUi()
        {
            this.Text = "Top 10 Market Cap Dashboard - " + StudentInfo.FullName + " (" + StudentInfo.FacultyNumber + ")";
            this.Width = 1200;
            this.Height = 700;

            // Menu
            var menu = new MenuStrip();

            var file = new ToolStripMenuItem("File");
            file.DropDownItems.Add("Exit", null, (s, e) => this.Close());

            var view = new ToolStripMenuItem("View");
            view.DropDownItems.Add("Refresh now", null, async (s, e) => await SafeRefreshAsync());
            view.DropDownItems.Add("Reload market caps", null, async (s, e) => await SafeLoadMarketCapsAsync());

            var help = new ToolStripMenuItem("Help");
            help.DropDownItems.Add("About", null, (s, e) =>
            {
                MessageBox.Show(
                    "Project: Top 10 Market Cap Dashboard\n" +
                    "Student: " + StudentInfo.FullName + "\n" +
                    "FN: " + StudentInfo.FacultyNumber,
                    "About",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            });

            menu.Items.Add(file);
            menu.Items.Add(view);
            menu.Items.Add(help);

            this.MainMenuStrip = menu;
            this.Controls.Add(menu);

            // Main split: left grid, right chart+summary
            var split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.SplitterDistance = 520;

            // Grid
            _grid = new DataGridView();
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.AutoGenerateColumns = false;
            _grid.RowHeadersVisible = false;

            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Rank", HeaderText = "#", Width = 40 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Symbol", HeaderText = "Symbol", Width = 70 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Name", HeaderText = "Name", Width = 170 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Price", HeaderText = "Price", Width = 80, DefaultCellStyle = new DataGridViewCellStyle { Format = "0.00" } });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ChangePercent", HeaderText = "Chg%", Width = 70, DefaultCellStyle = new DataGridViewCellStyle { Format = "0.00" } });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MarketCap", HeaderText = "MktCap", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "0,,.00B" } });

            _grid.CellFormatting += (s, e) =>
            {
                if (_grid.Columns[e.ColumnIndex].DataPropertyName == "ChangePercent" && e.Value != null)
                {
                    double v;
                    if (double.TryParse(e.Value.ToString(), out v))
                        e.CellStyle.ForeColor = v >= 0 ? Color.LimeGreen : Color.IndianRed;
                }
            };

            _grid.SelectionChanged += (s, e) => UpdateChartFromSelection();

            split.Panel1.Controls.Add(_grid);

            // Right split: chart (top) + summary (bottom)
            var right = new SplitContainer();
            right.Dock = DockStyle.Fill;
            right.Orientation = Orientation.Horizontal;
            right.SplitterDistance = 380;

            _chart = new ChartPanel();
            _chart.Dock = DockStyle.Fill;
            _chart.BackColor = Color.FromArgb(20, 20, 20);

            _summary = new RichTextBox();
            _summary.Dock = DockStyle.Fill;
            _summary.ReadOnly = true;
            _summary.BackColor = Color.FromArgb(15, 15, 15);
            _summary.ForeColor = Color.White;
            _summary.Font = new Font("Segoe UI", 10, FontStyle.Regular);

            right.Panel1.Controls.Add(_chart);
            right.Panel2.Controls.Add(_summary);

            split.Panel2.Controls.Add(right);

            // Bottom ticker
            _ticker = new TickerPanel();
            _ticker.Dock = DockStyle.Bottom;
            _ticker.Height = 40;
            _ticker.BackColor = Color.FromArgb(30, 30, 30);
            _ticker.SetTickerText("Loading...");

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Controls.Add(split);
            mainPanel.Controls.Add(_ticker);

            this.Controls.Add(mainPanel);
            mainPanel.BringToFront();
        }

        private async Task SafeLoadMarketCapsAsync()
        {
            try
            {
                _ticker.SetTickerText("Loading market caps...");
                await LoadMarketCapsAsync(_cts.Token);
                _ticker.SetTickerText("Market caps loaded. Refreshing...");
            }
            catch (Exception ex)
            {
                _ticker.SetTickerText("MarketCap error: " + ex.Message);
            }
        }

        private async Task LoadMarketCapsAsync(CancellationToken ct)
        {
            _marketCaps.Clear();

            foreach (string s in _symbols)
            {
                ct.ThrowIfCancellationRequested();

                FinnhubProfileDto p = await _client.GetProfile2Async(s, ct);

                // If API returns empty profile, set 0 (still allows app to run)
                double mc = 0;
                string name = s;

                if (p != null)
                {
                    mc = p.marketCapitalization;
                    if (!string.IsNullOrWhiteSpace(p.name)) name = p.name;
                }

                _marketCaps[s] = mc;
            }
        }

        private async Task SafeRefreshAsync()
        {
            try
            {
                await RefreshDataAsync(_cts.Token);
            }
            catch (Exception ex)
            {
                if (_ticker != null) _ticker.SetTickerText("Error: " + ex.Message);
            }
        }

        private async Task RefreshDataAsync(CancellationToken ct)
        {
            // If you hit rate limits, reduce symbols or increase refresh interval.
            var merged = new List<StockViewModel>();

            foreach (string s in _symbols)
            {
                ct.ThrowIfCancellationRequested();

                FinnhubQuoteDto q = await _client.GetQuoteAsync(s, ct);

                double mc;
                if (!_marketCaps.TryGetValue(s, out mc)) mc = 0;

                double price = (q != null) ? q.c : 0;
                double dp = (q != null) ? q.dp : 0;

                merged.Add(new StockViewModel
                {
                    Symbol = s,
                    Name = s, 
                    Price = price,
                    ChangePercent = dp,
                    MarketCap = mc
                });

                PushHistory(s, price);
            }

            // Sort by market cap desc, take top 10
            var top10 = merged.OrderByDescending(x => x.MarketCap).Take(10).ToList();
            for (int i = 0; i < top10.Count; i++) top10[i].Rank = i + 1;

            _grid.DataSource = top10;

            _ticker.SetTickerText(BuildTickerText(top10));
            UpdateSummary(top10);

            if (_grid.Rows.Count > 0 && _grid.SelectedRows.Count == 0)
                _grid.Rows[0].Selected = true;

            UpdateChartFromSelection();
        }

        private void PushHistory(string symbol, double price)
        {
            if (string.IsNullOrWhiteSpace(symbol)) return;

            Queue<double> q;
            if (!_priceHistory.TryGetValue(symbol, out q))
            {
                q = new Queue<double>();
                _priceHistory[symbol] = q;
            }

            q.Enqueue(price);
            while (q.Count > HistorySize)
                q.Dequeue();
        }

        private void UpdateChartFromSelection()
        {
            if (_grid.SelectedRows.Count == 0) return;

            var vm = _grid.SelectedRows[0].DataBoundItem as StockViewModel;
            if (vm == null) return;

            Queue<double> q;
            if (_priceHistory.TryGetValue(vm.Symbol, out q))
                _chart.SetSeries(q.ToArray());
        }

        private string BuildTickerText(List<StockViewModel> top10)
        {
            return string.Join("   |   ", top10.Select(x =>
            {
                string sign = x.ChangePercent >= 0 ? "+" : "";
                return x.Symbol + " " + x.Price.ToString("0.00") + " (" + sign + x.ChangePercent.ToString("0.00") + "%)";
            }));
        }

        private void UpdateSummary(List<StockViewModel> top10)
        {
            _summary.Clear();

            _summary.SelectionFont = new Font(_summary.Font, FontStyle.Bold);
            _summary.AppendText("Top 10 by Market Cap (Finnhub profile2 cache)\n");
            _summary.SelectionFont = new Font(_summary.Font, FontStyle.Regular);

            _summary.AppendText("Updated: " + DateTime.Now.ToString("HH:mm:ss") + "\n\n");

            foreach (var x in top10)
            {
                _summary.SelectionColor = Color.Gainsboro;
                _summary.AppendText(x.Rank + ". " + x.Symbol + "  ");

                _summary.SelectionColor = x.ChangePercent >= 0 ? Color.LimeGreen : Color.IndianRed;
                string sign = x.ChangePercent >= 0 ? "+" : "";
                _summary.AppendText(sign + x.ChangePercent.ToString("0.00") + "%  ");

                _summary.SelectionColor = Color.Gainsboro;

                // show raw value.
                _summary.AppendText("MktCap: " + x.MarketCap.ToString("0.##") + "\n");
            }

            _summary.SelectionColor = Color.White;
        }
    }
}
