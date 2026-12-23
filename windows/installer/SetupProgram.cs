using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace YangiLotinSetup
{
    internal static class SetupProgram
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }
    }

    internal static class Theme
    {
        public static readonly Color GroupedBg = Color.FromArgb(242, 242, 247);
        public static readonly Color CardBg = Color.White;
        public static readonly Color Separator = Color.FromArgb(229, 229, 234);
        public static readonly Color Red = Color.FromArgb(255, 59, 48);
        public static readonly Color RedDark = Color.FromArgb(215, 0, 21);
        public static readonly Color RedSoftBg = Color.FromArgb(255, 240, 239);
        public static readonly Color TextPrimary = Color.FromArgb(28, 28, 30);
        public static readonly Color TextSecondary = Color.FromArgb(142, 142, 147);
        public static readonly Color FillNeutral = Color.FromArgb(232, 232, 237);

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            var path = new GraphicsPath();
            if (d <= 0.5f) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class SetupCard : Panel
    {
        public int CornerRadius { get; set; }

        public SetupCard()
        {
            CornerRadius = 16;
            BackColor = Theme.GroupedBg;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var bg = new SolidBrush(Parent != null ? Parent.BackColor : Theme.GroupedBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(rect, CornerRadius))
            using (var fill = new SolidBrush(Theme.CardBg))
            using (var pen = new Pen(Color.FromArgb(232, 232, 238), 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
            base.OnPaint(e);
        }
    }

    internal sealed class SetupSwitch : Control
    {
        private bool _checked = true;
        private float _knob = 1f;
        private readonly Timer _timer = new Timer();

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                _timer.Start();
                Invalidate();
            }
        }

        public SetupSwitch()
        {
            Cursor = Cursors.Hand;
            BackColor = Color.White;
            Size = new Size(48, 28);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            _timer.Interval = 14;
            _timer.Tick += (s, e) =>
            {
                float target = _checked ? 1f : 0f;
                float diff = target - _knob;
                if (Math.Abs(diff) < 0.06f) { _knob = target; _timer.Stop(); }
                else { _knob += diff * 0.35f; }
                Invalidate();
            };
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            Checked = !Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var bg = new SolidBrush(Color.White)) { g.FillRectangle(bg, ClientRectangle); }

            var track = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float rad = track.Height / 2f;

            Color offC = Color.FromArgb(228, 228, 232);
            Color onC = Enabled ? Theme.Red : Color.FromArgb(205, 205, 210);
            int r = (int)(offC.R + (onC.R - offC.R) * _knob);
            int gr = (int)(offC.G + (onC.G - offC.G) * _knob);
            int b = (int)(offC.B + (onC.B - offC.B) * _knob);

            using (var p = Theme.RoundedRect(track, rad))
            using (var br = new SolidBrush(Color.FromArgb(r, gr, b)))
            {
                g.FillPath(br, p);
            }

            float inset = Math.Max(2f, track.Height * 0.085f);
            float d = track.Height - inset * 2f;
            float kx = track.X + inset + (track.Width - inset * 2f - d) * _knob;
            float ky = track.Y + inset;

            using (var sh = new SolidBrush(Color.FromArgb(34, 0, 0, 0))) { g.FillEllipse(sh, kx, ky + 1.2f, d, d); }
            using (var kb = new SolidBrush(Color.White)) { g.FillEllipse(kb, kx, ky, d, d); }
        }
    }

    internal sealed class SetupButton : Button
    {
        private bool _hover;
        private bool _down;

        public bool IsPrimary { get; set; }
        public int CornerRadius { get; set; }

        public SetupButton()
        {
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

            using (var clear = new SolidBrush(Parent != null ? Parent.BackColor : Theme.GroupedBg))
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
            else if (IsPrimary)
            {
                fill = _down ? Color.FromArgb(196, 18, 22)
                     : _hover ? Color.FromArgb(236, 44, 36)
                     : Theme.Red;
                textColor = Color.White;
            }
            else
            {
                fill = _down ? Color.FromArgb(212, 212, 220)
                     : _hover ? Color.FromArgb(222, 222, 229)
                     : Theme.FillNeutral;
                textColor = Theme.TextPrimary;
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(rect, CornerRadius))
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

    internal sealed class SetupForm : Form
    {
        private readonly float _scale;
        private readonly Label _titleLabel;
        private readonly Label _subtitleLabel;
        private readonly SetupCard _optionsCard;
        private readonly SetupSwitch _swStartup;
        private readonly SetupSwitch _swDesktop;
        private readonly SetupCard _finishCard;
        private readonly SetupSwitch _swLaunch;
        private readonly SetupCard _pathCard;
        private readonly Label _pathText;
        private readonly SetupButton _primaryBtn;
        private readonly SetupButton _cancelBtn;

        private bool _installed;
        private string _installedExePath;

        public SetupForm()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                _scale = g.DpiX / 96f;
            }

            Text = "YangiLotin o‘rnatish";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(410), S(496));
            BackColor = Theme.GroupedBg;
            Font = new Font("Segoe UI", 9.5f);
            Icon = LoadIcon("YangiLotinSetup.app.ico");

            int pad = S(20);
            int cardW = ClientSize.Width - pad * 2;

            // Centered Red iOS App Icon
            var logo = new PictureBox
            {
                Location = new Point((ClientSize.Width - S(70)) / 2, S(18)),
                Size = new Size(S(70), S(70)),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Theme.GroupedBg,
                Image = LoadImage("YangiLotinSetup.logo_128.png")
            };
            Controls.Add(logo);

            _titleLabel = new Label
            {
                Text = "YangiLotin",
                Location = new Point(pad, S(94)),
                Size = new Size(cardW, S(28)),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary
            };
            Controls.Add(_titleLabel);

            _subtitleLabel = new Label
            {
                Text = "Yangi o‘zbek lotin alifbosi",
                Location = new Point(pad + S(8), S(124)),
                Size = new Size(cardW - S(16), S(22)),
                TextAlign = ContentAlignment.TopCenter,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Theme.TextSecondary
            };
            Controls.Add(_subtitleLabel);

            // 4-tile Red iOS Alphabet Preview Card
            var alphaCard = new SetupCard
            {
                Location = new Point(pad, S(154)),
                Size = new Size(cardW, S(76)),
                CornerRadius = S(16)
            };
            alphaCard.Paint += PaintAlphaTiles;
            Controls.Add(alphaCard);

            // Options Card (iOS Settings style with animated switches)
            _optionsCard = new SetupCard
            {
                Location = new Point(pad, S(242)),
                Size = new Size(cardW, S(104)),
                CornerRadius = S(16)
            };
            _optionsCard.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Separator, 1f))
                {
                    e.Graphics.DrawLine(pen, S(16), S(52), cardW - S(16), S(52));
                }
            };
            Controls.Add(_optionsCard);

            var lblStart = new Label
            {
                Text = "Windows bilan ishga tushsin",
                Location = new Point(S(16), S(16)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.8f),
                ForeColor = Theme.TextPrimary
            };
            _optionsCard.Controls.Add(lblStart);

            _swStartup = new SetupSwitch
            {
                Location = new Point(cardW - S(64), S(12)),
                Size = new Size(S(50), S(29)),
                Checked = true
            };
            _optionsCard.Controls.Add(_swStartup);

            var lblDesk = new Label
            {
                Text = "Ish stolida yorliq yaratish",
                Location = new Point(S(16), S(68)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.8f),
                ForeColor = Theme.TextPrimary
            };
            _optionsCard.Controls.Add(lblDesk);

            _swDesktop = new SetupSwitch
            {
                Location = new Point(cardW - S(64), S(64)),
                Size = new Size(S(50), S(29)),
                Checked = true
            };
            _optionsCard.Controls.Add(_swDesktop);

            // Finish Card (shown after installation completes)
            _finishCard = new SetupCard
            {
                Location = new Point(pad, S(242)),
                Size = new Size(cardW, S(54)),
                CornerRadius = S(16),
                Visible = false
            };
            Controls.Add(_finishCard);

            var lblLaunch = new Label
            {
                Text = "Hozir ishga tushirish",
                Location = new Point(S(16), S(17)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 10f),
                ForeColor = Theme.TextPrimary
            };
            _finishCard.Controls.Add(lblLaunch);

            _swLaunch = new SetupSwitch
            {
                Location = new Point(cardW - S(64), S(13)),
                Size = new Size(S(50), S(29)),
                Checked = true
            };
            _finishCard.Controls.Add(_swLaunch);

            // Install Path Card (never clipped!)
            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "YangiLotin"
            );

            _pathCard = new SetupCard
            {
                Location = new Point(pad, S(358)),
                Size = new Size(cardW, S(60)),
                CornerRadius = S(16)
            };
            Controls.Add(_pathCard);

            var pathCaption = new Label
            {
                Text = "O‘RNATISH MANZILI",
                Location = new Point(S(16), S(9)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = Theme.TextSecondary
            };
            _pathCard.Controls.Add(pathCaption);

            _pathText = new Label
            {
                Text = defaultDir,
                Location = new Point(S(16), S(28)),
                Size = new Size(cardW - S(32), S(22)),
                AutoEllipsis = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Theme.TextPrimary
            };
            _pathCard.Controls.Add(_pathText);

            // Bottom Full-Width iOS Pill Buttons
            int gap = S(10);
            int cancelW = S(124);
            int primaryW = cardW - cancelW - gap;

            _cancelBtn = new SetupButton
            {
                Text = "Bekor qilish",
                Location = new Point(pad, S(434)),
                Size = new Size(cancelW, S(42)),
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                IsPrimary = false,
                CornerRadius = S(13)
            };
            _cancelBtn.Click += (s, e) => Close();
            Controls.Add(_cancelBtn);

            _primaryBtn = new SetupButton
            {
                Text = "O‘rnatish",
                Location = new Point(pad + cancelW + gap, S(434)),
                Size = new Size(primaryW, S(42)),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                IsPrimary = true,
                CornerRadius = S(13)
            };
            _primaryBtn.Click += OnPrimaryClick;
            Controls.Add(_primaryBtn);

            AcceptButton = _primaryBtn;
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        private void PaintAlphaTiles(object sender, PaintEventArgs e)
        {
            var panel = (Panel)sender;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            string[,] pairs = new string[,]
            {
                { "o'", "ö" },
                { "g'", "ğ" },
                { "sh", "ş" },
                { "ch", "ç" }
            };

            int pad = S(10);
            int gap = S(8);
            float tileW = (panel.Width - pad * 2 - gap * 3) / 4f;
            float tileH = panel.Height - pad * 2;

            using (var bg = new SolidBrush(Theme.RedSoftBg))
            using (var fNew = new Font("Segoe UI", 15.5f, FontStyle.Bold))
            using (var fOld = new Font("Segoe UI", 9.2f))
            using (var bNew = new SolidBrush(Theme.RedDark))
            using (var bOld = new SolidBrush(Theme.TextSecondary))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                for (int i = 0; i < 4; i++)
                {
                    float x = pad + i * (tileW + gap);
                    using (var p = Theme.RoundedRect(new RectangleF(x, pad, tileW, tileH), S(11)))
                    {
                        g.FillPath(bg, p);
                    }
                    g.DrawString(pairs[i, 1], fNew, bNew, new RectangleF(x, pad + S(3), tileW, tileH * 0.56f), sf);
                    g.DrawString(pairs[i, 0], fOld, bOld, new RectangleF(x, pad + tileH * 0.56f, tileW, tileH * 0.36f), sf);
                }
            }
        }

        private void OnPrimaryClick(object sender, EventArgs e)
        {
            if (_installed)
            {
                if (_swLaunch.Checked && !string.IsNullOrEmpty(_installedExePath) && File.Exists(_installedExePath))
                {
                    try { Process.Start(_installedExePath); } catch { }
                }
                Close();
                return;
            }

            try
            {
                _primaryBtn.Enabled = false;
                _cancelBtn.Enabled = false;
                _primaryBtn.Text = "O‘rnatilmoqda...";
                Application.DoEvents();

                foreach (var p in Process.GetProcessesByName("YangiLotin"))
                {
                    try { p.Kill(); p.WaitForExit(1500); } catch { }
                }

                string installDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    "YangiLotin"
                );
                Directory.CreateDirectory(installDir);
                string exePath = Path.Combine(installDir, "YangiLotin.exe");
                string icoPath = Path.Combine(installDir, "YangiLotin-sh.ico");

                using (var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("YangiLotinSetup.YangiLotin.exe"))
                {
                    if (payload == null) throw new InvalidOperationException("YangiLotin.exe topilmadi.");
                    using (var fs = new FileStream(exePath, FileMode.Create, FileAccess.Write))
                    {
                        payload.CopyTo(fs);
                    }
                }

                using (var icoStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("YangiLotinSetup.app.ico"))
                {
                    if (icoStream != null)
                    {
                        using (var fs = new FileStream(icoPath, FileMode.Create, FileAccess.Write))
                        {
                            icoStream.CopyTo(fs);
                        }
                    }
                }

                string iconRef = File.Exists(icoPath) ? icoPath + ",0" : exePath + ",0";

                string startMenuLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    "YangiLotin.lnk"
                );
                CreateShortcut(startMenuLnk, exePath, installDir, "Yangi o‘zbek lotin alifbosi", iconRef);

                if (_swDesktop.Checked)
                {
                    string desktopLnk = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                        "YangiLotin.lnk"
                    );
                    CreateShortcut(desktopLnk, exePath, installDir, "Yangi o‘zbek lotin alifbosi", iconRef);
                }

                SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);

                using (var runKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (runKey != null)
                    {
                        if (_swStartup.Checked)
                            runKey.SetValue("YangiLotin", "\"" + exePath + "\" /tray");
                        else
                            runKey.DeleteValue("YangiLotin", false);
                    }
                }

                using (var unKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\YangiLotin"))
                {
                    if (unKey != null)
                    {
                        unKey.SetValue("DisplayName", "YangiLotin");
                        unKey.SetValue("DisplayVersion", "1.0.0");
                        unKey.SetValue("Publisher", "YangiLotin");
                        unKey.SetValue("DisplayIcon", exePath);
                        unKey.SetValue("UninstallString", "\"" + exePath + "\" /uninstall");
                        unKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        unKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }

                _installed = true;
                _installedExePath = exePath;

                _titleLabel.Text = "Tayyor!";
                _subtitleLabel.Text = "YangiLotin muvaffaqiyatli o‘rnatildi.";
                _optionsCard.Visible = false;
                _pathCard.Visible = false;
                _finishCard.Visible = true;
                _cancelBtn.Visible = false;

                int pad = S(20);
                _primaryBtn.Location = new Point(pad, S(312));
                _primaryBtn.Size = new Size(ClientSize.Width - pad * 2, S(42));
                _primaryBtn.Text = "Tugatish";
                _primaryBtn.Enabled = true;
                ClientSize = new Size(S(410), S(374));
            }
            catch (Exception ex)
            {
                _primaryBtn.Text = "O‘rnatish";
                _primaryBtn.Enabled = true;
                _cancelBtn.Enabled = true;
                MessageBox.Show("O‘rnatishda xatolik: " + ex.Message, "YangiLotin", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description, string iconLocation)
        {
            try
            {
                if (File.Exists(shortcutPath)) File.Delete(shortcutPath);
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconLocation });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                Marshal.FinalReleaseComObject(shortcut);
                Marshal.FinalReleaseComObject(shell);
            }
            catch
            {
            }
        }

        private static Icon LoadIcon(string name)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s != null) return new Icon(s);
            }
            return SystemIcons.Application;
        }

        private static Image LoadImage(string name)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s != null) return Image.FromStream(s);
            }
            return null;
        }
    }
}
