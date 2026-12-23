using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace YangiLotin
{
    internal static class IosTheme
    {
        public static readonly Color GroupedBg = Color.FromArgb(242, 242, 247);      // iOS #F2F2F7
        public static readonly Color CardBg = Color.White;                            // #FFFFFF
        public static readonly Color Separator = Color.FromArgb(229, 229, 234);       // iOS #E5E5EA
        public static readonly Color Red = Color.FromArgb(255, 59, 48);               // iOS System Red #FF3B30
        public static readonly Color RedDark = Color.FromArgb(215, 0, 21);            // iOS Crimson #D70015
        public static readonly Color RedSoftBg = Color.FromArgb(255, 240, 239);       // Soft red pill tint
        public static readonly Color Green = Color.FromArgb(52, 199, 89);             // iOS System Green #34C759
        public static readonly Color TextPrimary = Color.FromArgb(28, 28, 30);        // iOS Label #1C1C1E
        public static readonly Color TextSecondary = Color.FromArgb(142, 142, 147);   // iOS Secondary #8E8E93
        public static readonly Color FillNeutral = Color.FromArgb(232, 232, 237);     // iOS Neutral fill

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            var path = new GraphicsPath();
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class IosCardPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color CardFill { get; set; }
        public Color BorderColor { get; set; }

        public IosCardPanel()
        {
            CornerRadius = 16;
            CardFill = IosTheme.CardBg;
            BorderColor = Color.FromArgb(232, 232, 238);
            BackColor = IosTheme.GroupedBg;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var outer = new SolidBrush(Parent != null ? Parent.BackColor : IosTheme.GroupedBg))
            {
                g.FillRectangle(outer, ClientRectangle);
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = IosTheme.RoundedRect(rect, CornerRadius))
            using (var fill = new SolidBrush(CardFill))
            using (var border = new Pen(BorderColor, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }
            base.OnPaint(e);
        }
    }

    internal sealed class IosToggleSwitch : Control
    {
        private bool _checked;
        private float _knobPos;
        private readonly Timer _animTimer = new Timer();

        public Color OnColor { get; set; }
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                _animTimer.Start();
                Invalidate();
            }
        }

        public void SetCheckedImmediate(bool value)
        {
            _checked = value;
            _knobPos = value ? 1f : 0f;
            _animTimer.Stop();
            Invalidate();
        }

        public IosToggleSwitch()
        {
            OnColor = IosTheme.Red;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.White;
            Size = new Size(48, 28);

            _animTimer.Interval = 14;
            _animTimer.Tick += (s, e) =>
            {
                float target = _checked ? 1f : 0f;
                float diff = target - _knobPos;
                if (Math.Abs(diff) < 0.06f)
                {
                    _knobPos = target;
                    _animTimer.Stop();
                }
                else
                {
                    _knobPos += diff * 0.35f;
                }
                Invalidate();
            };
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            Checked = !Checked;
            var h = CheckedChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var bg = new SolidBrush(Color.White))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            float pad = 1f;
            var track = new RectangleF(pad, pad, Width - pad * 2 - 0.5f, Height - pad * 2 - 0.5f);
            float radius = track.Height / 2f;

            Color offColor = Color.FromArgb(228, 228, 232);
            Color onColor = Enabled ? OnColor : Color.FromArgb(200, 200, 206);
            int r = (int)(offColor.R + (onColor.R - offColor.R) * _knobPos);
            int gr = (int)(offColor.G + (onColor.G - offColor.G) * _knobPos);
            int b = (int)(offColor.B + (onColor.B - offColor.B) * _knobPos);

            using (var path = IosTheme.RoundedRect(track, radius))
            using (var brush = new SolidBrush(Color.FromArgb(r, gr, b)))
            {
                g.FillPath(brush, path);
            }

            float inset = Math.Max(2f, track.Height * 0.085f);
            float knobD = track.Height - inset * 2f;
            float minX = track.X + inset;
            float maxX = track.Right - inset - knobD;
            float kx = minX + (maxX - minX) * _knobPos;
            float ky = track.Y + inset;

            // Subtle Apple drop shadow under thumb
            using (var shadow = new SolidBrush(Color.FromArgb(34, 0, 0, 0)))
            {
                g.FillEllipse(shadow, kx, ky + 1.2f, knobD, knobD);
            }
            using (var knob = new SolidBrush(Color.White))
            {
                g.FillEllipse(knob, kx, ky, knobD, knobD);
            }
        }
    }

    internal enum IosButtonStyle
    {
        PrimaryRed,
        TintedRed,
        SecondaryGray
    }

    internal sealed class IosButton : Button
    {
        private bool _hover;
        private bool _down;

        public IosButtonStyle ButtonStyle { get; set; }
        public int CornerRadius { get; set; }

        public IosButton()
        {
            ButtonStyle = IosButtonStyle.PrimaryRed;
            CornerRadius = 12;
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (var clear = new SolidBrush(Parent != null ? Parent.BackColor : IosTheme.GroupedBg))
            {
                g.FillRectangle(clear, ClientRectangle);
            }

            Color fill;
            Color textColor;

            if (!Enabled)
            {
                fill = Color.FromArgb(228, 228, 233);
                textColor = Color.FromArgb(165, 165, 172);
            }
            else if (ButtonStyle == IosButtonStyle.PrimaryRed)
            {
                fill = _down ? Color.FromArgb(196, 18, 22)
                     : _hover ? Color.FromArgb(236, 44, 36)
                     : IosTheme.Red;
                textColor = Color.White;
            }
            else if (ButtonStyle == IosButtonStyle.TintedRed)
            {
                fill = _down ? Color.FromArgb(255, 214, 212)
                     : _hover ? Color.FromArgb(255, 226, 224)
                     : IosTheme.RedSoftBg;
                textColor = IosTheme.RedDark;
            }
            else
            {
                fill = _down ? Color.FromArgb(212, 212, 220)
                     : _hover ? Color.FromArgb(222, 222, 229)
                     : IosTheme.FillNeutral;
                textColor = IosTheme.TextPrimary;
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = IosTheme.RoundedRect(rect, CornerRadius))
            using (var brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
            );
        }
    }
}
