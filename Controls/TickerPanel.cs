//Student: Божидар Бисеров Досев | FN: f113085
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Project.Controls
{
    public sealed class TickerPanel : DoubleBufferedPanel
    {
        private float _offsetX = 0f;
        private string _text = "Loading...";
        private Font _font = new Font("Segoe UI", 10, FontStyle.Bold);

        public void SetTickerText(string text)
        {
            _text = string.IsNullOrWhiteSpace(text) ? " " : text;
            Invalidate();
        }

        public void Step(float pixels)
        {
            _offsetX -= pixels;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.Clear(BackColor);

            SizeF size = g.MeasureString(_text, _font);

            if (_offsetX < -size.Width)
                _offsetX = Width;

            float y = (Height - size.Height) / 2f;

            using (SolidBrush brush = new SolidBrush(Color.White))
            {
                g.DrawString(_text, _font, brush, _offsetX, y);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _font != null)
            {
                _font.Dispose();
                _font = null;
            }
            base.Dispose(disposing);
        }
    }
}
