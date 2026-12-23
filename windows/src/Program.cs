using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace YangiLotin
{
    internal static class Program
    {
        private const string MutexName = @"Local\YangiLotinSingleInstance";
        private const string WakeEventName = @"Local\YangiLotinWakeEvent";

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Any(a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase) ||
                              a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)))
            {
                Application.Run(new UninstallForm());
                return;
            }

            bool startInTray = args.Any(a => a.Equals("/tray", StringComparison.OrdinalIgnoreCase) ||
                                             a.Equals("--tray", StringComparison.OrdinalIgnoreCase));

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Signal existing instance to open its window
                    try
                    {
                        using (var ev = EventWaitHandle.OpenExisting(WakeEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch { }
                    return;
                }

                using (var wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeEventName))
                {
                    Application.Run(new TrayApplicationContext(startInTray, wakeEvent));
                }
            }
        }
    }
}
