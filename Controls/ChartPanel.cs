// Project: Project | Student: Божидар Бисеров Досев | FN: f113085
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Project.Controls
{
    public sealed class ChartPanel : DoubleBufferedPanel
    {
        private readonly List<double> _series = new List<double>();

        public void SetSeries(IEnumerable<double> points)
        {
            _series.Clear();
            if (points != null)
                _series.AddRange(points);

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.Clear(BackColor);

            if (_series.Count < 2)
                return;

            double min = _series.Min();
            double max = _series.Max();
            if (Math.Abs(max - min) < 1e-9) max = min + 1;

            Rectangle rect = ClientRectangle;
            rect.Inflate(-10, -10);

            using (Pen borderPen = new Pen(Color.Gray, 1))
            {
                g.DrawRectangle(borderPen, rect);
            }

            PointF[] pts = new PointF[_series.Count];
            for (int i = 0; i < _series.Count; i++)
            {
                float x = rect.Left + (float)i * rect.Width / (_series.Count - 1);
                float norm = (float)((_series[i] - min) / (max - min));
                float y = rect.Bottom - norm * rect.Height;
                pts[i] = new PointF(x, y);
            }

            using (Pen linePen = new Pen(Color.DodgerBlue, 2))
            {
                g.DrawLines(linePen, pts);
            }
        }
    }
}
