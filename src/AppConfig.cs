using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BlinkNote
{
    internal sealed class AppConfig
    {
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegistryName = "BlinkNote";

        public uint HotkeyModifiers { get; set; }
        public uint HotkeyKey { get; set; }
        public bool DarkMode { get; set; }
        public bool TopMost { get; set; }
        public bool AutoHideOnBlur { get; set; }
        public float FontSize { get; set; }
        public int WindowX { get; set; }
        public int WindowY { get; set; }
        public int WindowWidth { get; set; }
        public int WindowHeight { get; set; }
        public string ActiveNoteId { get; set; }
        public double Opacity { get; set; }
        public string CustomNotesDir { get; set; }
        public bool FirstRunNotified { get; set; }
        public bool AutoCheckUpdate { get; set; }
        public long LastUpdateCheckUtc { get; set; }

        public static string DataDir
        {
            get
            {
                string custom = Environment.GetEnvironmentVariable("BLINKNOTE_DATA_DIR");
                if (!string.IsNullOrWhiteSpace(custom)) return custom.Trim();
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "BlinkNote");
            }
        }

        public static string DefaultNotesDir
        {
            get { return Path.Combine(DataDir, "notes"); }
        }

        public string ResolvedNotesDir
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(CustomNotesDir))
                {
                    return CustomNotesDir.Trim();
                }
                return DefaultNotesDir;
            }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(DataDir, "config.ini"); }
        }

        public AppConfig()
        {
            HotkeyModifiers = NativeMethods.MOD_ALT;
            HotkeyKey = (uint)Keys.Q;
            DarkMode = DetectSystemDarkMode();
            TopMost = true;
            AutoHideOnBlur = false;
            FontSize = 11.0f;
            WindowX = -1;
            WindowY = -1;
            WindowWidth = 460;
            WindowHeight = 360;
            ActiveNoteId = "";
            Opacity = 0.98;
            CustomNotesDir = "";
            FirstRunNotified = false;
            AutoCheckUpdate = true;
            LastUpdateCheckUtc = 0;
        }

        public static bool DetectSystemDarkMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int)
                        {
                            return ((int)val) == 0;
                        }
                    }
                }
            }
            catch
            {
            }
            return true;
        }

        public static AppConfig Load()
        {
            AppConfig cfg = new AppConfig();
            try
            {
                if (!File.Exists(ConfigPath)) return cfg;
                string[] lines = File.ReadAllLines(ConfigPath, Encoding.UTF8);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();

                    uint uVal;
                    int iVal;
                    long lVal;
                    float fVal;
                    double dVal;
                    bool bVal;

                    if (k == "HotkeyModifiers" && uint.TryParse(v, out uVal)) cfg.HotkeyModifiers = uVal;
                    else if (k == "HotkeyKey" && uint.TryParse(v, out uVal)) cfg.HotkeyKey = uVal;
                    else if (k == "DarkMode" && bool.TryParse(v, out bVal)) cfg.DarkMode = bVal;
                    else if (k == "TopMost" && bool.TryParse(v, out bVal)) cfg.TopMost = bVal;
                    else if (k == "AutoHideOnBlur" && bool.TryParse(v, out bVal)) cfg.AutoHideOnBlur = bVal;
                    else if (k == "FontSize" && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out fVal))
                    {
                        if (fVal >= 8f && fVal <= 28f) cfg.FontSize = fVal;
                    }
                    else if (k == "WindowX" && int.TryParse(v, out iVal)) cfg.WindowX = iVal;
                    else if (k == "WindowY" && int.TryParse(v, out iVal)) cfg.WindowY = iVal;
                    else if (k == "WindowWidth" && int.TryParse(v, out iVal) && iVal >= 300) cfg.WindowWidth = iVal;
                    else if (k == "WindowHeight" && int.TryParse(v, out iVal) && iVal >= 220) cfg.WindowHeight = iVal;
                    else if (k == "ActiveNoteId") cfg.ActiveNoteId = v;
                    else if (k == "CustomNotesDir") cfg.CustomNotesDir = v;
                    else if (k == "FirstRunNotified" && bool.TryParse(v, out bVal)) cfg.FirstRunNotified = bVal;
                    else if (k == "AutoCheckUpdate" && bool.TryParse(v, out bVal)) cfg.AutoCheckUpdate = bVal;
                    else if (k == "LastUpdateCheckUtc" && long.TryParse(v, out lVal)) cfg.LastUpdateCheckUtc = lVal;
                    else if (k == "Opacity" && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dVal))
                    {
                        if (dVal >= 0.65 && dVal <= 1.0) cfg.Opacity = dVal;
                    }
                }
            }
            catch
            {
            }
            return cfg;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# BlinkNote Configuration");
                sb.AppendLine("HotkeyModifiers=" + HotkeyModifiers);
                sb.AppendLine("HotkeyKey=" + HotkeyKey);
                sb.AppendLine("DarkMode=" + DarkMode);
                sb.AppendLine("TopMost=" + TopMost);
                sb.AppendLine("AutoHideOnBlur=" + AutoHideOnBlur);
                sb.AppendLine("FontSize=" + FontSize.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("WindowX=" + WindowX);
                sb.AppendLine("WindowY=" + WindowY);
                sb.AppendLine("WindowWidth=" + WindowWidth);
                sb.AppendLine("WindowHeight=" + WindowHeight);
                sb.AppendLine("ActiveNoteId=" + (ActiveNoteId ?? ""));
                sb.AppendLine("CustomNotesDir=" + (CustomNotesDir ?? ""));
                sb.AppendLine("FirstRunNotified=" + FirstRunNotified);
                sb.AppendLine("AutoCheckUpdate=" + AutoCheckUpdate);
                sb.AppendLine("LastUpdateCheckUtc=" + LastUpdateCheckUtc);
                sb.AppendLine("Opacity=" + Opacity.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                File.WriteAllText(ConfigPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public string GetHotkeyDisplayString()
        {
            return FormatHotkey(HotkeyModifiers, (Keys)HotkeyKey);
        }

        public static string FormatHotkey(uint modifiers, Keys key)
        {
            List<string> parts = new List<string>();
            if ((modifiers & NativeMethods.MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((modifiers & NativeMethods.MOD_ALT) != 0) parts.Add("Alt");
            if ((modifiers & NativeMethods.MOD_SHIFT) != 0) parts.Add("Shift");
            if ((modifiers & NativeMethods.MOD_WIN) != 0) parts.Add("Win");
            parts.Add(FormatKeyName(key));
            return string.Join(" + ", parts.ToArray());
        }

        public static string FormatKeyName(Keys key)
        {
            switch (key)
            {
                case Keys.Oemtilde: return "~";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "=";
                case Keys.OemOpenBrackets: return "[";
                case Keys.OemCloseBrackets: return "]";
                case Keys.OemPipe: return "\\";
                case Keys.OemSemicolon: return ";";
                case Keys.OemQuotes: return "'";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemQuestion: return "/";
                case Keys.Space: return "Space";
                default:
                    string name = key.ToString();
                    if (name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1]))
                    {
                        return name.Substring(1);
                    }
                    return name;
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppRegistryName);
                    return val != null && val.ToString().Length > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (key == null) return false;
                    if (enable)
                    {
                        string exePath = Application.ExecutablePath;
                        key.SetValue(AppRegistryName, "\"" + exePath + "\" --silent");
                    }
                    else
                    {
                        key.DeleteValue(AppRegistryName, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
