using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace YangiLotin
{
    public sealed class OsdForm : Form
    {
        private readonly Timer _holdTimer = new Timer();
        private readonly Timer _fadeTimer = new Timer();
        private string _message = "";
        private bool _enabledState = true;

        public OsdForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            Size = new Size(340, 48);
            BackColor = Color.FromArgb(28, 28, 30);

            _holdTimer.Interval = 1400;
            _holdTimer.Tick += (s, e) =>
            {
                _holdTimer.Stop();
                _fadeTimer.Start();
            };

            _fadeTimer.Interval = 25;
            _fadeTimer.Tick += (s, e) =>
            {
                if (Opacity > 0.08)
                {
                    Opacity -= 0.08;
                }
                else
                {
                    _fadeTimer.Stop();
                    Hide();
                }
            };
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_NOACTIVATE = 0x08000000;
                const int WS_EX_TOOLWINDOW = 0x00000080;
                const int WS_EX_TRANSPARENT = 0x00000020;
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public void ShowToast(string message, bool enabled)
        {
            _message = message;
            _enabledState = enabled;

            var area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(
                area.Left + (area.Width - Width) / 2,
                area.Bottom - Height - 64
            );

            UpdateRoundedRegion();
            _holdTimer.Stop();
            _fadeTimer.Stop();
            Opacity = 0.95;
            if (!Visible) Show();
            Invalidate();
            _holdTimer.Start();
        }

        private void UpdateRoundedRegion()
        {
            using (var path = CreatePillPath(new Rectangle(0, 0, Width, Height), 24))
            {
                Region = new Region(path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = CreatePillPath(rect, 24))
            using (var bg = new SolidBrush(Color.FromArgb(28, 28, 30)))
            using (var border = new Pen(Color.FromArgb(62, 62, 66), 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
            }

            Color dotColor = _enabledState
                ? Color.FromArgb(255, 59, 48)
                : Color.FromArgb(142, 142, 147);
            using (var dotBrush = new SolidBrush(dotColor))
            {
                g.FillEllipse(dotBrush, 18, (Height - 10) / 2, 10, 10);
            }

            using (var font = new Font("Segoe UI", 10.2f, FontStyle.Bold))
            using (var textBrush = new SolidBrush(Color.White))
            {
                var textRect = new RectangleF(38, 0, Width - 52, Height);
                var sf = new StringFormat
                {
                    Alignment = StringAlignment.Near,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(_message, font, textBrush, textRect, sf);
            }
        }

        private static GraphicsPath CreatePillPath(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
