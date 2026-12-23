using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace YangiLotin
{
    public sealed class KeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WH_MOUSE_LL = 14;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_MBUTTONDOWN = 0x0207;

        private const uint LLKHF_INJECTED = 0x10;
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        private const int VK_BACK = 0x08;
        private const int VK_TAB = 0x09;
        private const int VK_RETURN = 0x0D;
        private const int VK_SHIFT = 0x10;
        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12; // Alt
        private const int VK_CAPITAL = 0x14;
        private const int VK_ESCAPE = 0x1B;
        private const int VK_PRIOR = 0x21;
        private const int VK_DOWN = 0x28;
        private const int VK_DELETE = 0x2E;
        private const int VK_LWIN = 0x5B;
        private const int VK_RWIN = 0x5C;
        private const int VK_LSHIFT = 0xA0;
        private const int VK_RSHIFT = 0xA1;
        private const int VK_L = 0x4C;

        private static readonly IntPtr InjectedTag = new IntPtr(0x594C544E); // 'YLTN'

        private readonly ConverterEngine _engine = new ConverterEngine();
        private readonly LowLevelProc _kbdProc;
        private readonly LowLevelProc _mouseProc;
        private readonly BlockingCollection<string> _sendQueue = new BlockingCollection<string>();
        private Thread _senderThread;

        private IntPtr _kbdHook = IntPtr.Zero;
        private IntPtr _mouseHook = IntPtr.Zero;
        private IntPtr _lastForegroundHwnd = IntPtr.Zero;
        private string _cachedExeName;
        private uint _swallowedVk;

        public event Action ToggleHotkeyPressed;
        public event Action<string> ActiveAppDetected;

        public KeyboardHook()
        {
            _kbdProc = KeyboardCallback;
            _mouseProc = MouseCallback;
        }

        public bool Start()
        {
            if (_kbdHook != IntPtr.Zero) return true;

            _senderThread = new Thread(SenderLoop)
            {
                IsBackground = true,
                Priority = ThreadPriority.Highest,
                Name = "YangiLotinSender"
            };
            _senderThread.Start();

            IntPtr hMod = GetModuleHandle(null);
            _kbdHook = SetWindowsHookEx(WH_KEYBOARD_LL, _kbdProc, hMod, 0);
            _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);
            return _kbdHook != IntPtr.Zero;
        }

        public void ResetState()
        {
            _engine.Reset();
        }

        public void Dispose()
        {
            if (_kbdHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_kbdHook);
                _kbdHook = IntPtr.Zero;
            }
            if (_mouseHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
            }
            try { _sendQueue.CompleteAdding(); } catch { }
        }

        private void SenderLoop()
        {
            try
            {
                foreach (string text in _sendQueue.GetConsumingEnumerable())
                {
                    InjectBackspaceAndText(text);
                }
            }
            catch
            {
            }
        }

        private IntPtr MouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WM_LBUTTONDOWN || msg == WM_RBUTTONDOWN || msg == WM_MBUTTONDOWN)
                {
                    _engine.Reset();
                }
            }
            return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private IntPtr KeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0)
            {
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            var info = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));

            // Always pass through our own injected events and other synthetic keys immediately
            if (info.dwExtraInfo == InjectedTag || (info.flags & LLKHF_INJECTED) != 0)
            {
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            int msg = wParam.ToInt32();

            // Swallow matching KeyUp for a key whose KeyDown we replaced
            if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
            {
                if (_swallowedVk != 0 && info.vkCode == _swallowedVk)
                {
                    _swallowedVk = 0;
                    return new IntPtr(1);
                }
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            if (msg != WM_KEYDOWN && msg != WM_SYSKEYDOWN)
            {
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            int vk = (int)info.vkCode;
            bool ctrl = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
            bool alt = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;
            bool win = (GetAsyncKeyState(VK_LWIN) & 0x8000) != 0 || (GetAsyncKeyState(VK_RWIN) & 0x8000) != 0;

            // Global toggle shortcut: Ctrl + Alt + L
            if (ctrl && alt && !win && vk == VK_L)
            {
                _engine.Reset();
                _swallowedVk = info.vkCode;
                var handler = ToggleHotkeyPressed;
                if (handler != null) handler();
                return new IntPtr(1);
            }

            // Detect active window changes and cache exe name using fast Win32 call
            IntPtr fg = GetForegroundWindow();
            if (fg != _lastForegroundHwnd)
            {
                _lastForegroundHwnd = fg;
                _engine.Reset();
                _cachedExeName = FastGetProcessName(fg);
                if (!string.IsNullOrEmpty(_cachedExeName) &&
                    !_cachedExeName.Equals("YangiLotin.exe", StringComparison.OrdinalIgnoreCase))
                {
                    var appHandler = ActiveAppDetected;
                    if (appHandler != null) appHandler(_cachedExeName);
                }
            }

            var settings = AppSettings.Shared;
            if (!settings.Enabled)
            {
                _engine.Reset();
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            if (!string.IsNullOrEmpty(_cachedExeName) && settings.IsExcluded(_cachedExeName))
            {
                _engine.Reset();
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            // Skip modifier shortcuts (Ctrl+C, Alt+Tab, Win+R, etc.)
            if (ctrl || alt || win)
            {
                _engine.Reset();
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            // Do not reset pending state on pure Shift or CapsLock presses
            if (vk == VK_SHIFT || vk == VK_LSHIFT || vk == VK_RSHIFT || vk == VK_CAPITAL)
            {
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            // Backspace handling
            if (vk == VK_BACK)
            {
                var bsAction = _engine.HandleBackspace(settings.UndoOnBackspace);
                if (bsAction.Kind == KeyActionKind.UndoTo)
                {
                    _swallowedVk = info.vkCode;
                    _sendQueue.Add(bsAction.Text);
                    return new IntPtr(1);
                }
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            // Navigation keys reset state
            if (vk == VK_RETURN || vk == VK_TAB || vk == VK_ESCAPE || vk == VK_DELETE ||
                (vk >= VK_PRIOR && vk <= VK_DOWN))
            {
                _engine.Reset();
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            // Translate VK to Unicode according to the active focused window's keyboard layout
            char ch;
            if (!TryTranslateKey(fg, info.vkCode, info.scanCode, out ch))
            {
                _engine.Reset();
                return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
            }

            var action = _engine.HandleChar(ch);
            if (action.Kind == KeyActionKind.ReplaceWith || action.Kind == KeyActionKind.UndoTo)
            {
                _swallowedVk = info.vkCode;
                _sendQueue.Add(action.Text);
                return new IntPtr(1);
            }

            return CallNextHookEx(_kbdHook, nCode, wParam, lParam);
        }

        private static bool TryTranslateKey(IntPtr fgHwnd, uint vkCode, uint scanCode, out char ch)
        {
            ch = '\0';
            byte[] keyState = new byte[256];
            bool shiftDown = (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0
                          || (GetAsyncKeyState(VK_LSHIFT) & 0x8000) != 0
                          || (GetAsyncKeyState(VK_RSHIFT) & 0x8000) != 0;
            if (shiftDown) keyState[VK_SHIFT] = 0x80;
            if ((GetKeyState(VK_CAPITAL) & 0x0001) != 0) keyState[VK_CAPITAL] = 0x01;

            uint procId;
            uint threadId = GetWindowThreadProcessId(fgHwnd, out procId);

            // In UWP/Win11 Notepad/Electron apps, focused child window may belong to another thread
            var gti = new GUITHREADINFO();
            gti.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO));
            if (threadId != 0 && GetGUIThreadInfo(threadId, ref gti) && gti.hwndFocus != IntPtr.Zero)
            {
                uint focusPid;
                uint focusTid = GetWindowThreadProcessId(gti.hwndFocus, out focusPid);
                if (focusTid != 0) threadId = focusTid;
            }

            IntPtr layout = GetKeyboardLayout(threadId);
            if (layout == IntPtr.Zero) layout = GetKeyboardLayout(0);

            var sb = new StringBuilder(4);
            // Flag 0x04: do not disturb dead-key keyboard state (Win10 1607+)
            int rc = ToUnicodeEx(vkCode, scanCode, keyState, sb, sb.Capacity, 0x04, layout);
            if ((rc == 1 || rc == -1) && sb.Length >= 1)
            {
                ch = sb[0];
                return true;
            }
            return false;
        }

        private static void InjectBackspaceAndText(string text)
        {
            var inputs = new List<INPUT>(2 + text.Length * 2);

            // Release Shift temporarily only if held, or send VK_BACK cleanly;
            // Shift+Backspace deletes 1 char in standard editors, and KEYEVENTF_UNICODE ignores Shift.
            inputs.Add(MakeVkInput((ushort)VK_BACK, false));
            inputs.Add(MakeVkInput((ushort)VK_BACK, true));

            foreach (char c in text)
            {
                inputs.Add(MakeUnicodeInput(c, false));
                inputs.Add(MakeUnicodeInput(c, true));
            }

            var arr = inputs.ToArray();
            SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(INPUT)));
        }

        private static INPUT MakeVkInput(ushort vk, bool keyUp)
        {
            var input = new INPUT();
            input.type = INPUT_KEYBOARD;
            input.u.ki.wVk = vk;
            input.u.ki.wScan = 0;
            input.u.ki.dwFlags = keyUp ? KEYEVENTF_KEYUP : 0;
            input.u.ki.time = 0;
            input.u.ki.dwExtraInfo = InjectedTag;
            return input;
        }

        private static INPUT MakeUnicodeInput(char ch, bool keyUp)
        {
            var input = new INPUT();
            input.type = INPUT_KEYBOARD;
            input.u.ki.wVk = 0;
            input.u.ki.wScan = ch;
            input.u.ki.dwFlags = KEYEVENTF_UNICODE | (keyUp ? KEYEVENTF_KEYUP : 0);
            input.u.ki.time = 0;
            input.u.ki.dwExtraInfo = InjectedTag;
            return input;
        }

        private static string FastGetProcessName(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return null;
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return null;

            IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(512);
                int size = sb.Capacity;
                if (QueryFullProcessImageName(hProc, 0, sb, ref size))
                {
                    return Path.GetFileName(sb.ToString());
                }
            }
            catch
            {
            }
            finally
            {
                CloseHandle(hProc);
            }
            return null;
        }

        #region Win32 Interop

        private delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int left, top, right, bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public int cbSize;
            public uint flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ToUnicodeEx(
            uint wVirtKey,
            uint wScanCode,
            byte[] lpKeyState,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pwszBuff,
            int cchBuff,
            uint wFlags,
            IntPtr dwhkl
        );

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        #endregion
    }
}
