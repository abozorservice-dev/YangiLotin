using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace YangiLotin
{
    public sealed class MainForm : Form
    {
        private readonly float _scale;
        private readonly Image _logoImg;
        private readonly Panel _statusBadge;
        private readonly Label _statusSub;
        private readonly IosToggleSwitch _mainToggle;
        private readonly IosToggleSwitch _undoToggle;
        private readonly IosToggleSwitch _startupToggle;
        private readonly Panel _inputPill;
        private readonly TextBox _testBox;
        private bool _inputFocused;
        private bool _suppressEvents;

        public event Action ToggleRequested;

        public MainForm()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                _scale = g.DpiX / 96f;
            }

            Text = "YangiLotin";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(390), S(530));
            BackColor = IosTheme.GroupedBg;
            Font = new Font("Segoe UI", 9.5f);
            Icon = LoadEmbeddedIcon("YangiLotin.app.ico");
            _logoImg = LoadEmbeddedImage("YangiLotin.logo_128.png");

            int pad = S(18);
            int cardW = ClientSize.Width - pad * 2;
            int y = S(18);

            // 1. Top iOS Hero Card (Red App Icon + App Name + Live Status Pill + iOS Toggle)
            var heroCard = new IosCardPanel
            {
                Location = new Point(pad, y),
                Size = new Size(cardW, S(84)),
                CornerRadius = S(18)
            };
            Controls.Add(heroCard);

            var logoBox = new PictureBox
            {
                Location = new Point(S(14), S(14)),
                Size = new Size(S(56), S(56)),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                Image = _logoImg
            };
            heroCard.Controls.Add(logoBox);

            var titleLbl = new Label
            {
                Text = "YangiLotin",
                Location = new Point(S(80), S(16)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = IosTheme.TextPrimary
            };
            heroCard.Controls.Add(titleLbl);

            _statusBadge = new Panel
            {
                Location = new Point(S(80), S(46)),
                Size = new Size(S(10), S(10)),
                BackColor = Color.White
            };
            _statusBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var c = AppSettings.Shared.Enabled ? IosTheme.Red : Color.FromArgb(174, 174, 178);
                using (var b = new SolidBrush(c))
                {
                    e.Graphics.FillEllipse(b, 0, 0, _statusBadge.Width - 1, _statusBadge.Height - 1);
                }
            };
            heroCard.Controls.Add(_statusBadge);

            _statusSub = new Label
            {
                Location = new Point(S(95), S(42)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.2f),
                ForeColor = IosTheme.TextSecondary
            };
            heroCard.Controls.Add(_statusSub);

            _mainToggle = new IosToggleSwitch
            {
                Location = new Point(cardW - S(64), S(28)),
                Size = new Size(S(50), S(29)),
                OnColor = IosTheme.Red
            };
            _mainToggle.CheckedChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                var h = ToggleRequested;
                if (h != null) h();
            };
            heroCard.Controls.Add(_mainToggle);

            y += S(96);

            // 2. iOS 4-Tile Alphabet Preview Card
            var alphaCard = new IosCardPanel
            {
                Location = new Point(pad, y),
                Size = new Size(cardW, S(82)),
                CornerRadius = S(18)
            };
            alphaCard.Paint += PaintAlphabetStrip;
            Controls.Add(alphaCard);

            y += S(94);

            // 3. iOS Live Test Card
            var testCard = new IosCardPanel
            {
                Location = new Point(pad, y),
                Size = new Size(cardW, S(92)),
                CornerRadius = S(18)
            };
            Controls.Add(testCard);

            var testTitle = new Label
            {
                Text = "SINAB KO‘RING",
                Location = new Point(S(16), S(12)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = IosTheme.TextSecondary
            };
            testCard.Controls.Add(testTitle);

            _inputPill = new Panel
            {
                Location = new Point(S(14), S(36)),
                Size = new Size(cardW - S(28), S(40)),
                BackColor = Color.White
            };
            _inputPill.Paint += PaintInputPill;
            testCard.Controls.Add(_inputPill);

            _testBox = new TextBox
            {
                Location = new Point(S(12), S(10)),
                Width = _inputPill.Width - S(24),
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10.8f),
                BackColor = IosTheme.GroupedBg,
                ForeColor = IosTheme.TextPrimary
            };
            _testBox.GotFocus += (s, e) => { _inputFocused = true; _inputPill.Invalidate(); };
            _testBox.LostFocus += (s, e) => { _inputFocused = false; _inputPill.Invalidate(); };
            _inputPill.Controls.Add(_testBox);

            y += S(104);

            // 4. iOS Grouped Settings Card (Undo + Startup)
            var settingsCard = new IosCardPanel
            {
                Location = new Point(pad, y),
                Size = new Size(cardW, S(118)),
                CornerRadius = S(18)
            };
            settingsCard.Paint += (s, e) =>
            {
                using (var pen = new Pen(IosTheme.Separator, 1f))
                {
                    e.Graphics.DrawLine(pen, S(16), S(64), cardW - S(16), S(64));
                }
            };
            Controls.Add(settingsCard);

            // Row 1: Undo with clear Uzbek subtitle
            var undoLabel = new Label
            {
                Text = "Harfni orqaga qaytarish",
                Location = new Point(S(16), S(12)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.8f),
                ForeColor = IosTheme.TextPrimary
            };
            settingsCard.Controls.Add(undoLabel);

            var undoSub = new Label
            {
                Text = "ş ni Backspace bosib sh ga qaytaradi",
                Location = new Point(S(16), S(35)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = IosTheme.TextSecondary
            };
            settingsCard.Controls.Add(undoSub);

            _undoToggle = new IosToggleSwitch
            {
                Location = new Point(cardW - S(64), S(18)),
                Size = new Size(S(50), S(29)),
                OnColor = IosTheme.Red
            };
            _undoToggle.CheckedChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                AppSettings.Shared.SetUndoOnBackspace(_undoToggle.Checked);
            };
            settingsCard.Controls.Add(_undoToggle);

            // Row 2: Launch at login
            var startLabel = new Label
            {
                Text = "Windows bilan ishga tushsin",
                Location = new Point(S(16), S(79)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.8f),
                ForeColor = IosTheme.TextPrimary
            };
            settingsCard.Controls.Add(startLabel);

            _startupToggle = new IosToggleSwitch
            {
                Location = new Point(cardW - S(64), S(76)),
                Size = new Size(S(50), S(29)),
                OnColor = IosTheme.Red
            };
            _startupToggle.CheckedChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                AppSettings.Shared.SetLaunchAtLogin(_startupToggle.Checked, Application.ExecutablePath);
            };
            settingsCard.Controls.Add(_startupToggle);

            y += S(130);

            // 5. Bottom iOS Pill Buttons + Subtle Shortcut Hint
            int gap = S(10);
            int btnW = (cardW - gap) / 2;

            var guideBtn = new IosButton
            {
                Text = "Qo‘llanma",
                Location = new Point(pad, y),
                Size = new Size(btnW, S(40)),
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ButtonStyle = IosButtonStyle.TintedRed,
                CornerRadius = S(12)
            };
            guideBtn.Click += (s, e) => ShowGuideDialog();
            Controls.Add(guideBtn);

            var closeBtn = new IosButton
            {
                Text = "Yopish",
                Location = new Point(pad + btnW + gap, y),
                Size = new Size(cardW - btnW - gap, S(40)),
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ButtonStyle = IosButtonStyle.PrimaryRed,
                CornerRadius = S(12)
            };
            closeBtn.Click += (s, e) => Hide();
            Controls.Add(closeBtn);

            var footerHint = new Label
            {
                Text = "Tezkor tugma: Ctrl + Alt + L  •  Soat yonidagi Ş belgisi",
                Location = new Point(pad, y + S(48)),
                Size = new Size(cardW, S(22)),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = IosTheme.TextSecondary
            };
            Controls.Add(footerHint);

            RefreshStatus();
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        private void PaintAlphabetStrip(object sender, PaintEventArgs e)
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

            int outerPad = S(12);
            int gap = S(8);
            float tileW = (panel.Width - outerPad * 2 - gap * 3) / 4f;
            float tileH = panel.Height - outerPad * 2;

            using (var tileBg = new SolidBrush(IosTheme.RedSoftBg))
            using (var oldFont = new Font("Segoe UI", 9.5f, FontStyle.Regular))
            using (var newFont = new Font("Segoe UI", 16f, FontStyle.Bold))
            using (var oldBrush = new SolidBrush(IosTheme.TextSecondary))
            using (var newBrush = new SolidBrush(IosTheme.RedDark))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                for (int i = 0; i < 4; i++)
                {
                    float x = outerPad + i * (tileW + gap);
                    var r = new RectangleF(x, outerPad, tileW, tileH);
                    using (var path = IosTheme.RoundedRect(r, S(12)))
                    {
                        g.FillPath(tileBg, path);
                    }
                    g.DrawString(pairs[i, 1], newFont, newBrush, new RectangleF(x, outerPad + S(4), tileW, tileH * 0.56f), sf);
                    g.DrawString(pairs[i, 0], oldFont, oldBrush, new RectangleF(x, outerPad + tileH * 0.56f, tileW, tileH * 0.36f), sf);
                }
            }
        }

        private void PaintInputPill(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var r = new RectangleF(0.5f, 0.5f, _inputPill.Width - 1.5f, _inputPill.Height - 1.5f);
            using (var path = IosTheme.RoundedRect(r, S(11)))
            using (var bg = new SolidBrush(IosTheme.GroupedBg))
            {
                g.FillPath(bg, path);
                if (_inputFocused)
                {
                    using (var pen = new Pen(IosTheme.Red, 1.6f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
        }

        private void ShowGuideDialog()
        {
            string msg =
                "Eski lotinda yozavering, harflarni YangiLotin avtomatik almashtiradi:\n\n" +
                "      o'  →  ö          O'  →  Ö\n" +
                "      g'  →  ğ          G'  →  Ğ\n" +
                "      sh  →  ş          Sh  →  Ş\n" +
                "      ch  →  ç          Ch  →  Ç\n\n" +
                "• Yoqish / o‘chirish: soat yonidagi «Ş» belgisini bosing yoki Ctrl + Alt + L.\n" +
                "• Inglizcha so‘zda (masalan «show») almashtirish kerak bo‘lmasa, darhol Backspace bosing.\n" +
                "• Istalgan dasturda o‘chirish uchun «Ş» belgisini bosib «… dasturida ishlamasin»ni tanlang.\n\n" +
                "Yozganlaringiz saqlanmaydi va hech qayerga yuborilmaydi.";
            MessageBox.Show(this, msg, "YangiLotin: Qo‘llanma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public void RefreshStatus()
        {
            _suppressEvents = true;
            try
            {
                bool enabled = AppSettings.Shared.Enabled;
                _statusSub.Text = enabled ? "Yoqilgan • Eski lotinda yozing" : "O‘chirilgan • Harflar almashmaydi";
                _mainToggle.SetCheckedImmediate(enabled);
                _undoToggle.SetCheckedImmediate(AppSettings.Shared.UndoOnBackspace);
                _startupToggle.SetCheckedImmediate(AppSettings.Shared.LaunchAtLogin);
                _statusBadge.Invalidate();
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        public void FocusTestBox()
        {
            _testBox.Focus();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }

        public static Icon LoadEmbeddedIcon(string resourceName)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (s != null) return new Icon(s);
            }
            return SystemIcons.Application;
        }

        public static Image LoadEmbeddedImage(string resourceName)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (s != null) return Image.FromStream(s);
            }
            return null;
        }
    }
}
