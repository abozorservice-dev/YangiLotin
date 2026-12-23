using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace YangiLotin
{
    public sealed class TrayApplicationContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _menu;
        private readonly KeyboardHook _hook;
        private readonly MainForm _mainForm;
        private readonly OsdForm _osdForm;
        private readonly Icon _iconOn;
        private readonly Icon _iconOff;
        private readonly EventWaitHandle _wakeEvent;
        private string _lastExternalExe;

        public TrayApplicationContext(bool startInTray, EventWaitHandle wakeEvent)
        {
            _wakeEvent = wakeEvent;
            _iconOn = YangiLotin.MainForm.LoadEmbeddedIcon("YangiLotin.tray_on.ico");
            _iconOff = YangiLotin.MainForm.LoadEmbeddedIcon("YangiLotin.tray_off.ico");

            _mainForm = new MainForm();
            _osdForm = new OsdForm();
            _hook = new KeyboardHook();

            _menu = new ContextMenuStrip();
            _menu.Opening += (s, e) => RebuildMenu();

            _trayIcon = new NotifyIcon
            {
                Icon = AppSettings.Shared.Enabled ? _iconOn : _iconOff,
                Text = AppSettings.Shared.Enabled ? "YangiLotin: yoqilgan" : "YangiLotin: o‘chirilgan",
                ContextMenuStrip = _menu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => ShowMainWindow();

            _mainForm.ToggleRequested += () => ToggleEnabled(true);
            _hook.ToggleHotkeyPressed += () =>
            {
                if (_mainForm.IsHandleCreated)
                    _mainForm.BeginInvoke((Action)(() => ToggleEnabled(true)));
                else
                    ToggleEnabled(true);
            };
            _hook.ActiveAppDetected += exe => _lastExternalExe = exe;

            AppSettings.Shared.Changed += UpdateUI;

            // Ensure MainForm handle exists for cross-thread Invoke
            var _ = _mainForm.Handle;

            if (!_hook.Start())
            {
                MessageBox.Show(
                    "Klaviaturaga ulanib bo‘lmadi. Antivirus dasturni to‘sayotgan bo‘lishi mumkin.",
                    "YangiLotin",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }

            StartWakeListener();

            if (!startInTray)
            {
                ShowMainWindow();
            }
        }

        private void StartWakeListener()
        {
            if (_wakeEvent == null) return;
            var t = new Thread(() =>
            {
                while (true)
                {
                    try
                    {
                        _wakeEvent.WaitOne();
                        if (_mainForm.IsDisposed) break;
                        _mainForm.BeginInvoke((Action)ShowMainWindow);
                    }
                    catch
                    {
                        break;
                    }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void RebuildMenu()
        {
            _menu.Items.Clear();
            var settings = AppSettings.Shared;

            var titleItem = new ToolStripMenuItem("YangiLotin 1.0") { Enabled = false };
            _menu.Items.Add(titleItem);

            var toggleText = settings.Enabled
                ? "O‘chirish (hozir yoqilgan)\tCtrl+Alt+L"
                : "Yoqish (hozir o‘chirilgan)\tCtrl+Alt+L";
            _menu.Items.Add(toggleText, null, (s, e) => ToggleEnabled(true));
            _menu.Items.Add("Oynani ochish", null, (s, e) => ShowMainWindow());

            _menu.Items.Add(new ToolStripSeparator());

            if (!string.IsNullOrEmpty(_lastExternalExe))
            {
                string targetExe = _lastExternalExe;
                var exItem = new ToolStripMenuItem(targetExe + " dasturida ishlamasin")
                {
                    Checked = settings.IsExcluded(targetExe)
                };
                exItem.Click += (s, e) => settings.ToggleExcluded(targetExe);
                _menu.Items.Add(exItem);
            }

            var undoItem = new ToolStripMenuItem("Backspace almashtirishni qaytarsin")
            {
                Checked = settings.UndoOnBackspace
            };
            undoItem.Click += (s, e) => settings.SetUndoOnBackspace(!settings.UndoOnBackspace);
            _menu.Items.Add(undoItem);

            var startupItem = new ToolStripMenuItem("Windows bilan birga ishga tushsin")
            {
                Checked = settings.LaunchAtLogin
            };
            startupItem.Click += (s, e) => settings.SetLaunchAtLogin(!settings.LaunchAtLogin, Application.ExecutablePath);
            _menu.Items.Add(startupItem);

            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("Chiqish", null, (s, e) => ExitApp());
        }

        private void ToggleEnabled(bool showOsd)
        {
            var next = !AppSettings.Shared.Enabled;
            AppSettings.Shared.SetEnabled(next);
            _hook.ResetState();
            if (showOsd)
            {
                _osdForm.ShowToast(
                    next ? "Yangi alifbo yoqildi:  ö  ğ  ş  ç" : "Yangi alifbo o‘chirildi",
                    next
                );
            }
        }

        private void UpdateUI()
        {
            bool enabled = AppSettings.Shared.Enabled;
            _trayIcon.Icon = enabled ? _iconOn : _iconOff;
            _trayIcon.Text = enabled ? "YangiLotin: yoqilgan" : "YangiLotin: o‘chirilgan";
            _mainForm.RefreshStatus();
        }

        private void ShowMainWindow()
        {
            _mainForm.RefreshStatus();
            if (!_mainForm.Visible) _mainForm.Show();
            if (_mainForm.WindowState == FormWindowState.Minimized)
                _mainForm.WindowState = FormWindowState.Normal;
            _mainForm.Activate();
            _mainForm.FocusTestBox();
        }

        private void ExitApp()
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _hook.Dispose();
            _osdForm.Dispose();
            _mainForm.Dispose();
            ExitThread();
        }
    }
}
