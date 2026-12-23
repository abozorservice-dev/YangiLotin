using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace YangiLotin
{
    public sealed class AppSettings
    {
        public static readonly AppSettings Shared = new AppSettings();

        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "YangiLotin";

        private readonly string _settingsDir;
        private readonly string _settingsFile;
        private readonly HashSet<string> _excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public bool Enabled { get; set; }
        public bool UndoOnBackspace { get; set; }

        public event Action Changed;

        private AppSettings()
        {
            _settingsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "YangiLotin"
            );
            _settingsFile = Path.Combine(_settingsDir, "settings.ini");

            Enabled = true;
            UndoOnBackspace = true;
            // Empty by default so YangiLotin works in every app and window when enabled.
            Load();
        }

        public bool IsExcluded(string exeName)
        {
            if (string.IsNullOrEmpty(exeName)) return false;
            return _excluded.Contains(exeName);
        }

        public void ToggleExcluded(string exeName)
        {
            if (string.IsNullOrEmpty(exeName)) return;
            if (_excluded.Contains(exeName))
                _excluded.Remove(exeName);
            else
                _excluded.Add(exeName);
            Save();
            NotifyChanged();
        }

        public void SetEnabled(bool value)
        {
            if (Enabled == value) return;
            Enabled = value;
            Save();
            NotifyChanged();
        }

        public void SetUndoOnBackspace(bool value)
        {
            if (UndoOnBackspace == value) return;
            UndoOnBackspace = value;
            Save();
            NotifyChanged();
        }

        public bool LaunchAtLogin
        {
            get
            {
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                    {
                        return key != null && key.GetValue(RunValueName) != null;
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        public void SetLaunchAtLogin(bool enable, string exePath)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(RunValueName, "\"" + exePath + "\" /tray");
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch
            {
            }
            NotifyChanged();
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(_settingsFile)) return;
                foreach (var rawLine in File.ReadAllLines(_settingsFile, Encoding.UTF8))
                {
                    var line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("[")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();

                    if (k == "enabled")
                    {
                        Enabled = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (k == "undo")
                    {
                        UndoOnBackspace = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (k == "exclude")
                    {
                        _excluded.Clear();
                        foreach (var part in v.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            var trimmed = part.Trim();
                            if (trimmed.Length > 0) _excluded.Add(trimmed);
                        }
                    }
                }
            }
            catch
            {
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(_settingsDir);
                var sb = new StringBuilder();
                sb.AppendLine("[main]");
                sb.AppendLine("enabled=" + (Enabled ? "1" : "0"));
                sb.AppendLine("undo=" + (UndoOnBackspace ? "1" : "0"));
                var sorted = _excluded.OrderBy(x => x, StringComparer.OrdinalIgnoreCase);
                sb.AppendLine("exclude=" + string.Join(",", sorted));
                File.WriteAllText(_settingsFile, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private void NotifyChanged()
        {
            var handler = Changed;
            if (handler != null) handler();
        }
    }
}
