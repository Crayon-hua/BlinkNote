using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace BlinkNote
{
    internal sealed class UninstallSummary
    {
        public int NonEmptyNoteCount { get; set; }
        public int TotalCharCount { get; set; }
        public int ImageCount { get; set; }
        public bool HasUnsavedEdits { get; set; }
        public string NotesDir { get; set; }
        public List<string> TrackedNoteFiles { get; private set; }
        public List<string> TrackedImageFiles { get; private set; }

        public UninstallSummary()
        {
            TrackedNoteFiles = new List<string>();
            TrackedImageFiles = new List<string>();
        }
    }

    internal static class Uninstaller
    {
        public static UninstallSummary Analyze(NoteStore store)
        {
            UninstallSummary summary = new UninstallSummary();
            summary.NotesDir = store != null ? store.NotesDir : AppConfig.DefaultNotesDir;

            if (store != null)
            {
                foreach (NoteItem item in store.Notes)
                {
                    string text = (item.Content ?? "").Trim();
                    if (text.Length > 0)
                    {
                        summary.NonEmptyNoteCount++;
                        summary.TotalCharCount += (item.Content ?? "").Replace("\r", "").Replace("\n", "").Length;
                    }
                    if (item.Dirty)
                    {
                        summary.HasUnsavedEdits = true;
                    }
                    if (IsBlinkNoteManagedId(item.Id))
                    {
                        summary.TrackedNoteFiles.Add(store.GetNotePath(item.Id));
                    }
                    foreach (string img in item.ImageFiles)
                    {
                        summary.ImageCount++;
                        summary.TrackedImageFiles.Add(store.GetImagePath(img));
                    }
                }
            }

            return summary;
        }

        private static bool IsBlinkNoteManagedId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            return Regex.IsMatch(id, @"^\d{8}_\d{6}_[0-9a-fA-F]{4}$");
        }

        public static string BuildCleanupScript(
            int pid,
            string currentExePath,
            string dataDir,
            string notesDir,
            List<string> trackedNoteFiles,
            List<string> trackedImageFiles,
            bool deleteNotes)
        {
            string exeDir = Path.GetDirectoryName(currentExePath) ?? "";
            string localInstallDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BlinkNote");
            string startMenuShortcut = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Windows\Start Menu\Programs\BlinkNote.lnk");

            bool isCustomNotesDir = !string.IsNullOrWhiteSpace(notesDir) &&
                !IsSubPathOrSame(notesDir, dataDir);
            bool isInstalledInLocalAppData = !string.IsNullOrWhiteSpace(exeDir) &&
                string.Equals(NormalizePath(exeDir), NormalizePath(localInstallDir), StringComparison.OrdinalIgnoreCase);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("setlocal");
            sb.AppendLine("set \"EXE=" + currentExePath + "\"");
            sb.AppendLine("set \"EXE_NEW=" + Path.Combine(exeDir, "BlinkNote.exe.new") + "\"");
            sb.AppendLine("set \"DATA_DIR=" + dataDir + "\"");
            sb.AppendLine("set \"SHORTCUT=" + startMenuShortcut + "\"");

            // Wait for running process to exit
            sb.AppendLine("for /L %%i in (1,1,25) do (");
            sb.AppendLine("  tasklist /FI \"PID eq " + pid + "\" 2>nul | find \"" + pid + "\" >nul");
            sb.AppendLine("  if errorlevel 1 goto cleanup");
            sb.AppendLine("  ping -n 2 127.0.0.1 >nul");
            sb.AppendLine(")");

            sb.AppendLine(":cleanup");
            // Delete executable with retry
            sb.AppendLine("for /L %%i in (1,1,15) do (");
            sb.AppendLine("  if not exist \"%EXE%\" goto after_exe");
            sb.AppendLine("  del /F /Q \"%EXE%\" >nul 2>&1");
            sb.AppendLine("  if not exist \"%EXE%\" goto after_exe");
            sb.AppendLine("  ping -n 2 127.0.0.1 >nul");
            sb.AppendLine(")");
            sb.AppendLine(":after_exe");
            sb.AppendLine("if exist \"%EXE_NEW%\" del /F /Q \"%EXE_NEW%\" >nul 2>&1");

            // Delete Start Menu shortcut
            sb.AppendLine("if exist \"%SHORTCUT%\" del /F /Q \"%SHORTCUT%\" >nul 2>&1");

            // Remove %LocalAppData%\BlinkNote only if it matches the dedicated install folder and is empty
            if (isInstalledInLocalAppData)
            {
                sb.AppendLine("rd \"" + localInstallDir + "\" >nul 2>&1");
            }

            // Remove config and notes
            if (deleteNotes)
            {
                if (isCustomNotesDir)
                {
                    if (trackedNoteFiles != null)
                    {
                        foreach (string file in trackedNoteFiles)
                        {
                            if (!string.IsNullOrWhiteSpace(file))
                            {
                                sb.AppendLine("if exist \"" + file + "\" del /F /Q \"" + file + "\" >nul 2>&1");
                            }
                        }
                    }
                    if (trackedImageFiles != null)
                    {
                        foreach (string imgFile in trackedImageFiles)
                        {
                            if (!string.IsNullOrWhiteSpace(imgFile))
                            {
                                sb.AppendLine("if exist \"" + imgFile + "\" del /F /Q \"" + imgFile + "\" >nul 2>&1");
                            }
                        }
                        string customImagesDir = Path.Combine(notesDir, "images");
                        sb.AppendLine("rd \"" + customImagesDir + "\" >nul 2>&1");
                    }
                    string customIndex = Path.Combine(notesDir, "_tabs.tsv");
                    sb.AppendLine("if exist \"" + customIndex + "\" del /F /Q \"" + customIndex + "\" >nul 2>&1");
                    // Only remove custom notes dir if it is now completely empty (never delete user's other files)
                    sb.AppendLine("rd \"" + notesDir + "\" >nul 2>&1");
                }

                // Dedicated AppData\BlinkNote folder can be safely removed completely
                sb.AppendLine("if exist \"%DATA_DIR%\" rd /S /Q \"%DATA_DIR%\" >nul 2>&1");
            }
            else
            {
                // Keep notes, only remove config.ini
                string cfgPath = Path.Combine(dataDir, "config.ini");
                sb.AppendLine("if exist \"" + cfgPath + "\" del /F /Q \"" + cfgPath + "\" >nul 2>&1");
            }

            // Self-delete this temporary batch script
            sb.AppendLine("del /F /Q \"%~f0\" >nul 2>&1");
            return sb.ToString();
        }

        public static void LaunchSelfUninstall(UninstallSummary summary, bool deleteNotes)
        {
            // Immediately remove auto-start registry entry while still running
            AppConfig.SetAutoStart(false);

            string script = BuildCleanupScript(
                Process.GetCurrentProcess().Id,
                Application.ExecutablePath,
                AppConfig.DataDir,
                summary != null ? summary.NotesDir : AppConfig.DefaultNotesDir,
                summary != null ? summary.TrackedNoteFiles : null,
                summary != null ? summary.TrackedImageFiles : null,
                deleteNotes);

            string scriptPath = Path.Combine(
                Path.GetTempPath(),
                "blinknote_uninstall_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".cmd");

            File.WriteAllText(scriptPath, script, Encoding.Default);

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c \"" + scriptPath + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            Process.Start(psi);
        }

        private static string NormalizePath(string path)
        {
            try
            {
                return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return (path ?? "").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
        }

        private static bool IsSubPathOrSame(string candidate, string baseDir)
        {
            string c = NormalizePath(candidate);
            string b = NormalizePath(baseDir);
            if (string.Equals(c, b, StringComparison.OrdinalIgnoreCase)) return true;
            return c.StartsWith(b + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}
