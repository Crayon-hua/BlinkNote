using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace BlinkNote
{
    internal sealed class UpdateInfo
    {
        public string TagName { get; set; }
        public Version Version { get; set; }
        public string DownloadUrl { get; set; }
        public string ReleasePageUrl { get; set; }
        public string ReleaseNotes { get; set; }
    }

    internal static class UpdateChecker
    {
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/Crayon-hua/BlinkNote/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/Crayon-hua/BlinkNote/releases/latest";

        public static Version CurrentVersion
        {
            get
            {
                try
                {
                    Version v = Assembly.GetExecutingAssembly().GetName().Version;
                    if (v != null) return v;
                }
                catch
                {
                }
                return new Version(1, 0, 0, 0);
            }
        }

        public static string CurrentVersionDisplay
        {
            get
            {
                Version v = CurrentVersion;
                return string.Format("v{0}.{1}.{2}", v.Major, v.Minor, v.Build);
            }
        }

        private static void EnsureTls12()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072 | (SecurityProtocolType)12288;
            }
            catch
            {
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
            }
        }

        public static UpdateInfo CheckLatestSync()
        {
            EnsureTls12();

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(LatestReleaseApiUrl);
            req.Method = "GET";
            req.UserAgent = "BlinkNote/" + CurrentVersionDisplay;
            req.Accept = "application/vnd.github+json";
            req.Timeout = 10000;
            req.ReadWriteTimeout = 10000;

            string json;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                json = reader.ReadToEnd();
            }

            string tagName = ExtractJsonString(json, "tag_name");
            if (string.IsNullOrWhiteSpace(tagName)) return null;

            Version parsedVer = ParseVersion(tagName);
            if (parsedVer == null) return null;

            string htmlUrl = ExtractJsonString(json, "html_url");
            string body = ExtractJsonString(json, "body");
            string exeUrl = ExtractExeDownloadUrl(json);

            return new UpdateInfo
            {
                TagName = tagName,
                Version = parsedVer,
                DownloadUrl = string.IsNullOrEmpty(exeUrl)
                    ? ("https://github.com/Crayon-hua/BlinkNote/releases/download/" + tagName + "/BlinkNote.exe")
                    : exeUrl,
                ReleasePageUrl = string.IsNullOrEmpty(htmlUrl) ? ReleasesPageUrl : htmlUrl,
                ReleaseNotes = body ?? ""
            };
        }

        public static void CheckAsync(Action<UpdateInfo, Exception> onComplete)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    UpdateInfo info = CheckLatestSync();
                    if (onComplete != null) onComplete(info, null);
                }
                catch (Exception ex)
                {
                    if (onComplete != null) onComplete(null, ex);
                }
            });
        }

        public static bool IsNewer(UpdateInfo info)
        {
            if (info == null || info.Version == null) return false;
            return info.Version > NormalizeVersion(CurrentVersion);
        }

        public static Version ParseVersion(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return null;
            string cleaned = tag.Trim().TrimStart('v', 'V');
            int dash = cleaned.IndexOf('-');
            if (dash > 0) cleaned = cleaned.Substring(0, dash);
            Version v;
            if (!Version.TryParse(cleaned, out v)) return null;
            return NormalizeVersion(v);
        }

        private static Version NormalizeVersion(Version v)
        {
            int major = Math.Max(0, v.Major);
            int minor = Math.Max(0, v.Minor);
            int build = Math.Max(0, v.Build);
            int rev = Math.Max(0, v.Revision);
            return new Version(major, minor, build, rev);
        }

        public static string DownloadUpdateFile(string url, Action<int> onProgress)
        {
            EnsureTls12();

            string currentExe = Application.ExecutablePath;
            string exeDir = Path.GetDirectoryName(currentExe);
            string targetNew = Path.Combine(exeDir, "BlinkNote.exe.new");

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "BlinkNote/" + CurrentVersionDisplay;
            req.AllowAutoRedirect = true;
            req.Timeout = 20000;
            req.ReadWriteTimeout = 30000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream input = resp.GetResponseStream())
            using (FileStream output = new FileStream(targetNew, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                long total = resp.ContentLength;
                byte[] buffer = new byte[16384];
                long downloaded = 0;
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                    downloaded += read;
                    if (total > 0 && onProgress != null)
                    {
                        int pct = (int)Math.Min(100, (downloaded * 100L) / total);
                        onProgress(pct);
                    }
                }
            }

            // Verify downloaded file is a valid Windows PE executable ("MZ") and reasonable size
            FileInfo fi = new FileInfo(targetNew);
            if (!fi.Exists || fi.Length < 10240)
            {
                try { File.Delete(targetNew); } catch { }
                throw new InvalidDataException("下载的更新文件不完整，请稍后重试。");
            }

            byte[] header = new byte[2];
            using (FileStream fs = File.OpenRead(targetNew))
            {
                if (fs.Read(header, 0, 2) != 2 || header[0] != 0x4D || header[1] != 0x5A)
                {
                    try { File.Delete(targetNew); } catch { }
                    throw new InvalidDataException("下载的文件校验失败，请前往 GitHub 手动下载。");
                }
            }

            if (onProgress != null) onProgress(100);
            return targetNew;
        }

        public static void LaunchSelfReplaceAndRestart(string downloadedNewExePath)
        {
            string currentExe = Application.ExecutablePath;
            int pid = Process.GetCurrentProcess().Id;
            string scriptPath = Path.Combine(Path.GetTempPath(), "blinknote_update_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".cmd");

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("setlocal");
            sb.AppendLine("set \"SRC=" + downloadedNewExePath + "\"");
            sb.AppendLine("set \"DST=" + currentExe + "\"");
            sb.AppendLine("for /L %%i in (1,1,20) do (");
            sb.AppendLine("  tasklist /FI \"PID eq " + pid + "\" 2>nul | find \"" + pid + "\" >nul");
            sb.AppendLine("  if errorlevel 1 goto replace");
            sb.AppendLine("  ping -n 2 127.0.0.1 >nul");
            sb.AppendLine(")");
            sb.AppendLine(":replace");
            sb.AppendLine("for /L %%i in (1,1,15) do (");
            sb.AppendLine("  move /Y \"%SRC%\" \"%DST%\" >nul 2>&1");
            sb.AppendLine("  if not errorlevel 1 goto launch");
            sb.AppendLine("  ping -n 2 127.0.0.1 >nul");
            sb.AppendLine(")");
            sb.AppendLine(":launch");
            sb.AppendLine("start \"\" \"%DST%\"");
            sb.AppendLine("del \"%~f0\" >nul 2>&1");

            File.WriteAllText(scriptPath, sb.ToString(), Encoding.Default);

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

        private static string ExtractExeDownloadUrl(string json)
        {
            Match m = Regex.Match(
                json,
                "\"browser_download_url\"\\s*:\\s*\"([^\"]+BlinkNote\\.exe)\"",
                RegexOptions.IgnoreCase);
            return m.Success ? UnescapeJson(m.Groups[1].Value) : "";
        }

        private static string ExtractJsonString(string json, string key)
        {
            Match m = Regex.Match(
                json,
                "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
            return m.Success ? UnescapeJson(m.Groups[1].Value) : "";
        }

        private static string UnescapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char next = s[++i];
                    switch (next)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 < s.Length)
                            {
                                int code;
                                if (int.TryParse(s.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out code))
                                {
                                    sb.Append((char)code);
                                    i += 4;
                                }
                            }
                            break;
                        default:
                            sb.Append(next);
                            break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}
