using System.Drawing.Drawing2D;

namespace University_Attendance_System
{
    // One reusable "statistics" panel (numbers + 2 bars + donut chart).
    // It is drawn from database numbers passed to SetData(...).
    internal class AttendanceSummaryPanel : Panel
    {
        private int _total, _attended, _absent;
        private string _title = "Total";
        private float _progress = 1f;
        private readonly System.Windows.Forms.Timer _anim = new() { Interval = 15 };

        public AttendanceSummaryPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;

            _anim.Tick += (s, e) =>
            {
                _progress += 0.06f;
                if (_progress >= 1f)
                {
                    _progress = 1f;
                    _anim.Stop();
                }
                Invalidate();
            };
        }

        public void SetData(int total, int attended, int absent, string title)
        {
            _total = total;
            _attended = attended;
            _absent = absent;
            _title = title;
            _progress = 0f;
            _anim.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _anim.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var border = new Pen(Color.FromArgb(210, 210, 210)))
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            float t = 1f - (float)Math.Pow(1 - _progress, 3);
            double rate = _total == 0 ? 0 : _attended * 100.0 / _total;
            float presentRatio = _total == 0 ? 0 : (float)_attended / _total;
            float absentRatio = _total == 0 ? 0 : (float)_absent / _total;

            const int pad = 10;
            int donutSize = Math.Max(30, Height - 2 * pad);
            var donutRect = new Rectangle(Width - donutSize - pad, (Height - donutSize) / 2, donutSize, donutSize);

            const int textW = 150;
            using (var titleFont = new Font("Segoe UI", 10F, FontStyle.Bold))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                g.DrawString($"{_title}\n{_total}", titleFont, Brushes.Black,
                    new RectangleF(pad, pad, textW, Height - 2 * pad), sf);
            }

            int barX = pad + textW + 10;
            int barW = donutRect.Left - 20 - barX;
            if (barW < 60) return;

            int barH = Math.Max(14, Math.Min(28, (Height - 3 * pad) / 2));
            int y0 = (Height - (barH * 2 + pad)) / 2;

            DrawBar(g, new Rectangle(barX, y0, barW, barH), presentRatio * t,
                Color.FromArgb(46, 139, 87), Color.FromArgb(144, 238, 144),
                $"Present {_attended} / {_total}");
            DrawBar(g, new Rectangle(barX, y0 + barH + pad, barW, barH), absentRatio * t,
                Color.FromArgb(178, 34, 34), Color.FromArgb(250, 128, 114),
                $"Absent {_absent} / {_total}");

            DrawDonut(g, donutRect, t, rate);
        }

        private static void DrawBar(Graphics g, Rectangle track, float ratio, Color c1, Color c2, string caption)
        {
            using (var path = RoundedRect(track, 8))
            using (var bg = new SolidBrush(Color.FromArgb(230, 230, 230)))
                g.FillPath(bg, path);

            int w = (int)(track.Width * Math.Clamp(ratio, 0f, 1f));
            if (w > 2)
            {
                var fill = new Rectangle(track.X, track.Y, w, track.Height);
                using var path = RoundedRect(fill, 8);
                using var brush = new LinearGradientBrush(fill, c1, c2, LinearGradientMode.Horizontal);
                g.FillPath(brush, path);
            }

            using var font = new Font("Segoe UI", 9F, FontStyle.Bold);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(caption, font, Brushes.Black, track, sf);
        }

        private void DrawDonut(Graphics g, Rectangle r, float t, double rate)
        {
            int penW = Math.Max(6, r.Width / 7);
            var ring = Rectangle.Inflate(r, -(penW / 2 + 1), -(penW / 2 + 1));

            using var absentPen = new Pen(Color.FromArgb(178, 34, 34), penW);
            using var presentPen = new Pen(Color.FromArgb(46, 139, 87), penW);

            g.DrawEllipse(absentPen, ring);

            if (_total > 0 && _attended > 0)
            {
                float sweep = 360f * _attended / _total * t;
                g.DrawArc(presentPen, ring, -90, sweep);
            }

            using var font = new Font("Segoe UI", 10F, FontStyle.Bold);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString($"{rate * t:F0}%", font, Brushes.Black, r, sf);
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
