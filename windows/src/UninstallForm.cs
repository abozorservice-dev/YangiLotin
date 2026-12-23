using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace YangiLotin
{
    internal sealed class UninstallForm : Form
    {
        private readonly float _scale;
        private readonly IosButton _uninstallBtn;
        private readonly IosButton _cancelBtn;
        private readonly Label _bodyLabel;
        private readonly Label _pathValLabel;
        private readonly IosCardPanel _pathCard;
        private bool _done;

        public UninstallForm()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                _scale = g.DpiX / 96f;
            }

            Text = "YangiLotin o‘chirish";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(410), S(320));
            BackColor = IosTheme.GroupedBg;
            Font = new Font("Segoe UI", 9.5f);
            Icon = MainForm.LoadEmbeddedIcon("YangiLotin.tray_off.ico");

            int pad = S(20);
            int cardW = ClientSize.Width - pad * 2;

            var iconBox = new PictureBox
            {
                Location = new Point((ClientSize.Width - S(58)) / 2, S(20)),
                Size = new Size(S(58), S(58)),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = IosTheme.GroupedBg,
                Image = MainForm.LoadEmbeddedIcon("YangiLotin.tray_off.ico").ToBitmap()
            };
            Controls.Add(iconBox);

            var title = new Label
            {
                Text = "YangiLotinni o‘chirish",
                Location = new Point(pad, S(86)),
                Size = new Size(cardW, S(28)),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = IosTheme.TextPrimary
            };
            Controls.Add(title);

            _bodyLabel = new Label
            {
                Text = "Dastur va uning yorliqlari kompyuteringizdan o‘chiriladi.",
                Location = new Point(pad, S(116)),
                Size = new Size(cardW, S(36)),
                TextAlign = ContentAlignment.TopCenter,
                Font = new Font("Segoe UI", 9.4f),
                ForeColor = IosTheme.TextSecondary
            };
            Controls.Add(_bodyLabel);

            _pathCard = new IosCardPanel
            {
                Location = new Point(pad, S(162)),
                Size = new Size(cardW, S(64)),
                CornerRadius = S(14)
            };
            Controls.Add(_pathCard);

            var pathCaption = new Label
            {
                Text = "O‘CHIRILADIGAN MANZIL",
                Location = new Point(S(14), S(10)),
                AutoSize = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = IosTheme.TextSecondary
            };
            _pathCard.Controls.Add(pathCaption);

            string installDir = Path.GetDirectoryName(Application.ExecutablePath) ?? "";
            _pathValLabel = new Label
            {
                Text = installDir,
                Location = new Point(S(14), S(30)),
                Size = new Size(cardW - S(28), S(24)),
                AutoEllipsis = true,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = IosTheme.TextPrimary
            };
            _pathCard.Controls.Add(_pathValLabel);

            int gap = S(10);
            int btnW = (cardW - gap) / 2;

            _cancelBtn = new IosButton
            {
                Text = "Bekor qilish",
                Location = new Point(pad, S(250)),
                Size = new Size(btnW, S(42)),
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ButtonStyle = IosButtonStyle.SecondaryGray,
                CornerRadius = S(12)
            };
            _cancelBtn.Click += (s, e) => Close();
            Controls.Add(_cancelBtn);

            _uninstallBtn = new IosButton
            {
                Text = "O‘chirish",
                Location = new Point(pad + btnW + gap, S(250)),
                Size = new Size(cardW - btnW - gap, S(42)),
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ButtonStyle = IosButtonStyle.PrimaryRed,
                CornerRadius = S(12)
            };
            _uninstallBtn.Click += OnUninstallClick;
            Controls.Add(_uninstallBtn);

            AcceptButton = _uninstallBtn;
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            if (_done)
            {
                Close();
                return;
            }

            _uninstallBtn.Enabled = false;
            _cancelBtn.Enabled = false;

            var currentId = Process.GetCurrentProcess().Id;
            foreach (var p in Process.GetProcessesByName("YangiLotin"))
            {
                if (p.Id == currentId) continue;
                try { p.Kill(); p.WaitForExit(1500); } catch { }
            }

            try
            {
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (runKey != null) runKey.DeleteValue("YangiLotin", false);
                }
            }
            catch { }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\YangiLotin", false);
            }
            catch { }

            string desktopLnk = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "YangiLotin.lnk"
            );
            string startMenuLnk = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                "YangiLotin.lnk"
            );
            try { if (File.Exists(desktopLnk)) File.Delete(desktopLnk); } catch { }
            try { if (File.Exists(startMenuLnk)) File.Delete(startMenuLnk); } catch { }

            string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
            if (!string.IsNullOrEmpty(exeDir) && exeDir.EndsWith("YangiLotin", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var psi = new ProcessStartInfo("cmd.exe", "/C timeout /T 2 /NOBREAK > NUL & rmdir /S /Q \"" + exeDir + "\"")
                    {
                        WindowStyle = ProcessWindowStyle.Hidden,
                        CreateNoWindow = true
                    };
                    Process.Start(psi);
                }
                catch { }
            }

            _done = true;
            _bodyLabel.Text = "YangiLotin kompyuteringizdan muvaffaqiyatli o‘chirildi.";
            _pathCard.Visible = false;
            _uninstallBtn.Text = "Tugatish";
            _uninstallBtn.Enabled = true;
        }
    }
}
