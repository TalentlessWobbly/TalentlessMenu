using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Talentless Menu Installer")]
[assembly: AssemblyProduct("Talentless Menu")]
[assembly: AssemblyCompany("Talentless Wobbly")]
[assembly: AssemblyVersion("1.0.2.0")]
[assembly: AssemblyFileVersion("1.0.2.0")]

namespace TalentlessInstaller
{
    public sealed class InstallState
    {
        public bool HasGame;
        public bool HasBepInEx;
        public bool HasPlugin;
        public string PluginVersion = "";
        public string PluginSha256 = "";
    }

    public static class InstallerCore
    {
        public const string CreatorName = "Talentless Wobbly";
        public const string TargetVersion = "1.0.2";
        public const string GitHubRepo = "TalentlessWobbly/TalentlessMenu";
        public const string PluginReleasesApi = "https://api.github.com/repos/" + GitHubRepo + "/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/" + GitHubRepo + "/releases";
        public const string BepInExReleasesApi = "https://api.github.com/repos/BepInEx/BepInEx/releases";
        public const string BepInExFallbackUrl = "https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x64_5.4.23.5.zip";
        public const string PluginFileName = "TalentlessMenu.dll";
        public const long MaxDownloadBytes = 64L * 1024L * 1024L;

        public static bool IsAllowedGitHubUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            Uri u;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out u)) return false;
            if (!string.Equals(u.Scheme, "https", StringComparison.OrdinalIgnoreCase)) return false;
            string host = u.Host.ToLowerInvariant();
            return host == "github.com"
                || host == "api.github.com"
                || host.EndsWith(".github.com", StringComparison.OrdinalIgnoreCase)
                || host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsSafeZipDestination(string rootDirFull, string entryFullName, out string targetFullPath)
        {
            targetFullPath = "";
            if (string.IsNullOrEmpty(rootDirFull) || string.IsNullOrEmpty(entryFullName)) return false;
            if (Path.IsPathRooted(entryFullName)) return false;
            string rootNorm = Path.GetFullPath(rootDirFull).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string rel = entryFullName.Replace('/', Path.DirectorySeparatorChar);
            string combined = Path.GetFullPath(Path.Combine(rootNorm, rel));
            string prefix = rootNorm + Path.DirectorySeparatorChar;
            if (!combined.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            targetFullPath = combined;
            return true;
        }

        public static List<string> ParseSteamLibraryPaths(string vdfText)
        {
            List<string> results = new List<string>();
            if (string.IsNullOrEmpty(vdfText)) return results;
            MatchCollection matches = Regex.Matches(vdfText, "\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
            for (int i = 0; i < matches.Count; i++)
            {
                string raw = matches[i].Groups[1].Value;
                if (string.IsNullOrEmpty(raw)) continue;
                string cleaned = raw.Replace("\\\\", "\\").Trim();
                if (cleaned.Length > 0 && !results.Contains(cleaned)) results.Add(cleaned);
            }
            return results;
        }

        public static bool IsValidWobblyGameDir(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
            return File.Exists(Path.Combine(dir, "Wobbly Life.exe"))
                || File.Exists(Path.Combine(dir, "Wobbly Life_EOS.exe"));
        }

        public static string DetectWobblyLifeDirectory()
        {
            List<string> steamRoots = new List<string>();
            TryAddSteamRegPath(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath", steamRoots);
            TryAddSteamRegPath(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", steamRoots);
            TryAddSteamRegPath(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath", steamRoots);

            for (int i = 0; i < steamRoots.Count; i++)
            {
                string libVdf = Path.Combine(steamRoots[i], @"steamapps\libraryfolders.vdf");
                if (File.Exists(libVdf))
                {
                    try
                    {
                        List<string> libs = ParseSteamLibraryPaths(File.ReadAllText(libVdf, Encoding.UTF8));
                        for (int j = 0; j < libs.Count; j++)
                        {
                            string cand = Path.Combine(libs[j], @"steamapps\common\Wobbly Life");
                            if (IsValidWobblyGameDir(cand)) return cand;
                        }
                    }
                    catch { }
                }
                string directCand = Path.Combine(steamRoots[i], @"steamapps\common\Wobbly Life");
                if (IsValidWobblyGameDir(directCand)) return directCand;
            }

            DriveInfo[] drives = DriveInfo.GetDrives();
            for (int i = 0; i < drives.Length; i++)
            {
                if (!drives[i].IsReady) continue;
                string root = drives[i].RootDirectory.FullName;
                string[] guesses = new string[]
                {
                    Path.Combine(root, @"Program Files (x86)\Steam\steamapps\common\Wobbly Life"),
                    Path.Combine(root, @"SteamLibrary\steamapps\common\Wobbly Life"),
                    Path.Combine(root, @"Steam\steamapps\common\Wobbly Life"),
                    Path.Combine(root, @"Games\Wobbly Life")
                };
                for (int g = 0; g < guesses.Length; g++)
                {
                    if (IsValidWobblyGameDir(guesses[g])) return guesses[g];
                }
            }
            return "";
        }

        private static void TryAddSteamRegPath(RegistryKey hive, string subKey, string valueName, List<string> target)
        {
            try
            {
                using (RegistryKey k = hive.OpenSubKey(subKey))
                {
                    if (k == null) return;
                    string val = k.GetValue(valueName) as string;
                    if (!string.IsNullOrEmpty(val))
                    {
                        val = val.Replace('/', '\\').Trim();
                        if (val.Length > 0 && !target.Contains(val)) target.Add(val);
                    }
                }
            }
            catch { }
        }

        public static InstallState InspectInstallState(string gameDir)
        {
            InstallState st = new InstallState();
            if (!IsValidWobblyGameDir(gameDir)) return st;
            st.HasGame = true;
            st.HasBepInEx = File.Exists(Path.Combine(gameDir, "winhttp.dll"))
                && File.Exists(Path.Combine(gameDir, @"BepInEx\core\BepInEx.Preloader.dll"));
            string pluginPath = Path.Combine(gameDir, @"BepInEx\plugins\" + PluginFileName);
            if (File.Exists(pluginPath))
            {
                st.HasPlugin = true;
                try
                {
                    FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(pluginPath);
                    st.PluginVersion = fvi.FileVersion ?? "";
                }
                catch { }
                st.PluginSha256 = ComputeSha256(pluginPath);
            }
            return st;
        }

        public static bool IsWobblyRunning()
        {
            Process[] procs = Process.GetProcesses();
            for (int i = 0; i < procs.Length; i++)
            {
                try
                {
                    if (procs[i].ProcessName.IndexOf("Wobbly", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
                catch { }
            }
            return false;
        }

        public static string ComputeSha256(string filePath)
        {
            using (FileStream fs = File.OpenRead(filePath))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("X2"));
                return sb.ToString();
            }
        }

        public static int CompareSemVer(string versionA, string versionB)
        {
            int[] a = ParseSemVerParts(versionA);
            int[] b = ParseSemVerParts(versionB);
            for (int i = 0; i < 4; i++)
            {
                if (a[i] != b[i]) return a[i] > b[i] ? 1 : -1;
            }
            return 0;
        }

        private static int[] ParseSemVerParts(string raw)
        {
            int[] parts = new int[4];
            if (string.IsNullOrEmpty(raw)) return parts;
            string s = raw.Trim().TrimStart('v', 'V');
            int dash = s.IndexOf('-');
            if (dash >= 0) s = s.Substring(0, dash);
            string[] tokens = s.Split('.');
            for (int i = 0; i < tokens.Length && i < 4; i++)
            {
                int val;
                if (int.TryParse(tokens[i], out val) && val >= 0) parts[i] = val;
            }
            return parts;
        }

        public static void ParseLatestPluginRelease(string releaseJson, out string tagName, out string downloadUrl)
        {
            tagName = "";
            downloadUrl = "";
            if (string.IsNullOrEmpty(releaseJson)) return;
            Match tm = Regex.Match(releaseJson, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
            if (tm.Success) tagName = tm.Groups[1].Value;

            MatchCollection urls = Regex.Matches(releaseJson, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"");
            string zipFallback = "";
            for (int i = 0; i < urls.Count; i++)
            {
                string u = urls[i].Groups[1].Value;
                if (!IsAllowedGitHubUrl(u)) continue;
                if (u.EndsWith("/TalentlessMenu.dll", StringComparison.OrdinalIgnoreCase) || u.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    downloadUrl = u;
                    return;
                }
                if (zipFallback.Length == 0 && u.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && u.IndexOf("Installer", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    zipFallback = u;
                }
            }
            if (downloadUrl.Length == 0) downloadUrl = zipFallback;
        }

        public static string FindBepInEx54WinX64Url(string releasesArrayJson)
        {
            if (string.IsNullOrEmpty(releasesArrayJson)) return BepInExFallbackUrl;
            MatchCollection tagMatches = Regex.Matches(releasesArrayJson, "\"tag_name\"\\s*:\\s*\"(v?5\\.4\\.[0-9\\.]+)\"");
            for (int i = 0; i < tagMatches.Count; i++)
            {
                string tag = tagMatches[i].Groups[1].Value;
                int start = tagMatches[i].Index;
                int end = (i + 1 < tagMatches.Count) ? tagMatches[i + 1].Index : releasesArrayJson.Length;
                string slice = releasesArrayJson.Substring(start, end - start);
                MatchCollection assetUrls = Regex.Matches(slice, "\"browser_download_url\"\\s*:\\s*\"([^\"]+BepInEx_(?:win_)?x64[^\"]*\\.zip)\"", RegexOptions.IgnoreCase);
                for (int j = 0; j < assetUrls.Count; j++)
                {
                    string u = assetUrls[j].Groups[1].Value;
                    if (IsAllowedGitHubUrl(u)) return u;
                }
            }
            return BepInExFallbackUrl;
        }

        public static string HttpGetString(string url)
        {
            if (!IsAllowedGitHubUrl(url)) throw new InvalidOperationException("Blocked non-GitHub URL: " + url);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 12000;
            req.ReadWriteTimeout = 12000;
            req.UserAgent = "TalentlessMenuInstaller/" + TargetVersion;
            req.Accept = "application/vnd.github+json";
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                if (!IsAllowedGitHubUrl(resp.ResponseUri.ToString())) throw new InvalidOperationException("Unsafe redirect target.");
                using (Stream st = resp.GetResponseStream())
                using (StreamReader sr = new StreamReader(st, Encoding.UTF8))
                {
                    return sr.ReadToEnd();
                }
            }
        }

        public static void DownloadFileBounded(string url, string destPath, long maxBytes, Action<int> progressPct)
        {
            if (!IsAllowedGitHubUrl(url)) throw new InvalidOperationException("Blocked download URL: " + url);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 20000;
            req.ReadWriteTimeout = 20000;
            req.AllowAutoRedirect = true;
            req.UserAgent = "TalentlessMenuInstaller/" + TargetVersion;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                if (!IsAllowedGitHubUrl(resp.ResponseUri.ToString())) throw new InvalidOperationException("Unsafe redirect host.");
                if (resp.ContentLength > maxBytes) throw new IOException("Download exceeds size limit.");
                long total = resp.ContentLength > 0 ? resp.ContentLength : -1;
                long received = 0;
                byte[] buf = new byte[32768];
                using (Stream net = resp.GetResponseStream())
                using (FileStream fs = File.Create(destPath))
                {
                    int read;
                    while ((read = net.Read(buf, 0, buf.Length)) > 0)
                    {
                        received += read;
                        if (received > maxBytes) throw new IOException("Download exceeded max size cap.");
                        fs.Write(buf, 0, read);
                        if (progressPct != null && total > 0)
                        {
                            int pct = (int)Math.Min(100, (received * 100L) / total);
                            progressPct(pct);
                        }
                    }
                }
            }
        }

        public static void ExtractZipSafe(string zipPath, string destDir, bool preserveExistingConfigs, Action<string> log)
        {
            string destRoot = Path.GetFullPath(destDir);
            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                for (int i = 0; i < archive.Entries.Count; i++)
                {
                    ZipArchiveEntry entry = archive.Entries[i];
                    string targetPath;
                    if (!IsSafeZipDestination(destRoot, entry.FullName, out targetPath))
                    {
                        throw new InvalidDataException("Unsafe zip path blocked: " + entry.FullName);
                    }
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(targetPath);
                        continue;
                    }
                    string normEntry = entry.FullName.Replace('\\', '/');
                    if (preserveExistingConfigs && normEntry.IndexOf("BepInEx/config/", StringComparison.OrdinalIgnoreCase) >= 0 && File.Exists(targetPath))
                    {
                        if (log != null) log("Config beibehalten: " + normEntry);
                        continue;
                    }
                    string parent = Path.GetDirectoryName(targetPath);
                    if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                    entry.ExtractToFile(targetPath, true);
                }
            }
        }

        public static bool HasEmbeddedPlugin()
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceInfo(PluginFileName) != null;
        }

        public static bool ExtractEmbeddedPlugin(string destPath)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(PluginFileName))
            {
                if (s == null || s.Length <= 0) return false;
                string dir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                using (FileStream fs = File.Create(destPath))
                {
                    s.CopyTo(fs);
                }
                return File.Exists(destPath) && new FileInfo(destPath).Length > 0;
            }
        }

        public static bool ShouldDownloadRemote(string remoteTag, string embeddedVersion, bool hasEmbedded, string remoteUrl)
        {
            if (string.IsNullOrEmpty(remoteUrl)) return false;
            if (!hasEmbedded) return true;
            if (string.IsNullOrEmpty(remoteTag)) return false;
            return CompareSemVer(remoteTag, embeddedVersion) > 0;
        }
    }

#if !INSTALLER_TEST
    public sealed class MainForm : Form
    {
        private bool _isGerman;
        private string _gameDir = "";
        private string _latestGitTag = "";
        private string _latestPluginUrl = "";
        private bool _busy;

        private Button _langBtn;
        private Label _titleLbl;
        private Label _subLbl;
        private TextBox _pathBox;
        private Button _browseBtn;
        private Label _statusGameLbl;
        private Label _statusBepLbl;
        private Label _statusModLbl;
        private CheckBox _chkInstallBep;
        private CheckBox _chkKeepCfg;
        private ProgressBar _progress;
        private TextBox _logBox;
        private Button _installBtn;
        private Button _uninstallBtn;
        private Button _openPluginsBtn;
        private Button _openGithubBtn;

        public MainForm()
        {
            _isGerman = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("de", StringComparison.OrdinalIgnoreCase);
            BuildUi();
            _gameDir = InstallerCore.DetectWobblyLifeDirectory();
            _pathBox.Text = _gameDir;
            RefreshStatusLabels();
            AppendLog("Talentless Menu Installer v" + InstallerCore.TargetVersion + " (" + InstallerCore.CreatorName + ")");
            AppendLog("GitHub Repo: https://github.com/" + InstallerCore.GitHubRepo);
            CheckGitHubVersionAsync();
        }

        private string T(string de, string en) { return _isGerman ? de : en; }

        private void BuildUi()
        {
            Color bg = Color.FromArgb(18, 22, 30);
            Color panel = Color.FromArgb(26, 32, 44);
            Color accent = Color.FromArgb(46, 178, 232);
            Color green = Color.FromArgb(42, 168, 92);
            Color red = Color.FromArgb(198, 62, 68);

            Text = "Talentless Menu v" + InstallerCore.TargetVersion + " — Installer";
            Size = new Size(620, 520);
            MinimumSize = new Size(580, 480);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = bg;
            ForeColor = Color.FromArgb(236, 242, 250);
            Font = new Font("Segoe UI", 9.5f);

            _titleLbl = new Label { Text = "TALENTLESS MENU  v" + InstallerCore.TargetVersion, Location = new Point(20, 14), Size = new Size(460, 28), Font = new Font("Segoe UI", 14f, FontStyle.Bold), ForeColor = accent };
            _subLbl = new Label { Location = new Point(22, 42), Size = new Size(460, 18), Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(156, 174, 198) };
            _langBtn = new Button { Location = new Point(518, 16), Size = new Size(72, 28), BackColor = panel, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
            _langBtn.FlatAppearance.BorderColor = accent;
            _langBtn.Click += delegate { _isGerman = !_isGerman; ApplyLanguageText(); RefreshStatusLabels(); };

            Panel pathCard = new Panel { Location = new Point(20, 72), Size = new Size(570, 62), BackColor = panel };
            Label pathLbl = new Label { Text = "Wobbly Life Folder:", Location = new Point(12, 8), Size = new Size(300, 18), ForeColor = Color.FromArgb(170, 186, 208) };
            _pathBox = new TextBox { Location = new Point(12, 28), Size = new Size(445, 24), BackColor = Color.FromArgb(14, 18, 25), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _pathBox.TextChanged += delegate { _gameDir = _pathBox.Text.Trim(); RefreshStatusLabels(); };
            _browseBtn = new Button { Location = new Point(465, 27), Size = new Size(92, 25), BackColor = Color.FromArgb(38, 52, 74), FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
            _browseBtn.Click += OnBrowseClicked;
            pathCard.Controls.AddRange(new Control[] { pathLbl, _pathBox, _browseBtn });

            Panel statCard = new Panel { Location = new Point(20, 144), Size = new Size(570, 76), BackColor = panel };
            _statusGameLbl = new Label { Location = new Point(12, 8), Size = new Size(540, 18) };
            _statusBepLbl = new Label { Location = new Point(12, 29), Size = new Size(540, 18) };
            _statusModLbl = new Label { Location = new Point(12, 50), Size = new Size(540, 18) };
            statCard.Controls.AddRange(new Control[] { _statusGameLbl, _statusBepLbl, _statusModLbl });

            _chkInstallBep = new CheckBox { Checked = true, Location = new Point(22, 228), Size = new Size(560, 20), ForeColor = Color.FromArgb(215, 226, 240) };
            _chkKeepCfg = new CheckBox { Checked = true, Location = new Point(22, 250), Size = new Size(560, 20), ForeColor = Color.FromArgb(215, 226, 240) };

            _installBtn = new Button { Location = new Point(20, 278), Size = new Size(200, 36), BackColor = green, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            _installBtn.FlatAppearance.BorderSize = 0;
            _installBtn.Click += delegate { RunInstallAsync(); };

            _uninstallBtn = new Button { Location = new Point(228, 278), Size = new Size(118, 36), BackColor = red, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
            _uninstallBtn.FlatAppearance.BorderSize = 0;
            _uninstallBtn.Click += delegate { RunUninstall(); };

            _openPluginsBtn = new Button { Location = new Point(354, 278), Size = new Size(118, 36), BackColor = panel, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
            _openPluginsBtn.FlatAppearance.BorderColor = accent;
            _openPluginsBtn.Click += OnOpenPluginsClicked;

            _openGithubBtn = new Button { Location = new Point(480, 278), Size = new Size(110, 36), BackColor = panel, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
            _openGithubBtn.FlatAppearance.BorderColor = accent;
            _openGithubBtn.Click += delegate { try { Process.Start(InstallerCore.ReleasesPageUrl); } catch { } };

            _progress = new ProgressBar { Location = new Point(20, 324), Size = new Size(570, 16), Style = ProgressBarStyle.Continuous };
            _logBox = new TextBox { Location = new Point(20, 348), Size = new Size(570, 126), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.FromArgb(12, 15, 21), ForeColor = Color.FromArgb(182, 224, 196), BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 8.5f) };

            Controls.AddRange(new Control[]
            {
                _titleLbl, _subLbl, _langBtn, pathCard, statCard,
                _chkInstallBep, _chkKeepCfg,
                _installBtn, _uninstallBtn, _openPluginsBtn, _openGithubBtn,
                _progress, _logBox
            });

            ApplyLanguageText();
        }

        private void ApplyLanguageText()
        {
            _langBtn.Text = _isGerman ? "DE / EN" : "EN / DE";
            _subLbl.Text = T("Offizieller Downloader & Auto-Installer  •  by " + InstallerCore.CreatorName,
                "Official Downloader & Auto-Installer  •  by " + InstallerCore.CreatorName);
            _browseBtn.Text = T("Waehlen...", "Browse...");
            _chkInstallBep.Text = T("BepInEx 5.4 (x64) automatisch herunterladen & einrichten, falls es fehlt",
                "Automatically download & install BepInEx 5.4 (x64) if missing");
            _chkKeepCfg.Text = T("Vorhandene Konfigurationen (BepInEx/config) beim Update behalten",
                "Keep existing settings (BepInEx/config) when updating");
            _installBtn.Text = T("Installieren / Updaten", "Install / Update");
            _uninstallBtn.Text = T("Entfernen", "Uninstall");
            _openPluginsBtn.Text = T("Plugins-Ordner", "Plugins Folder");
            _openGithubBtn.Text = "GitHub";
        }

        private void RefreshStatusLabels()
        {
            if (InvokeRequired) { Invoke(new Action(RefreshStatusLabels)); return; }
            InstallState st = InstallerCore.InspectInstallState(_gameDir);
            _statusGameLbl.Text = st.HasGame
                ? T("1. Wobbly Life: Gefunden", "1. Wobbly Life: Found")
                : T("1. Wobbly Life: Nicht gefunden — bitte Spielordner waehlen", "1. Wobbly Life: Not found — please browse game folder");
            _statusGameLbl.ForeColor = st.HasGame ? Color.FromArgb(110, 232, 150) : Color.FromArgb(255, 198, 92);

            _statusBepLbl.Text = st.HasBepInEx
                ? T("2. BepInEx 5.4: Bereit", "2. BepInEx 5.4: Ready")
                : T("2. BepInEx 5.4: Fehlt (wird automatisch geladen)", "2. BepInEx 5.4: Missing (will be auto-installed)");
            _statusBepLbl.ForeColor = st.HasBepInEx ? Color.FromArgb(110, 232, 150) : Color.FromArgb(135, 200, 255);

            string remoteStr = string.IsNullOrEmpty(_latestGitTag) ? "" : ("  |  GitHub: " + _latestGitTag);
            _statusModLbl.Text = st.HasPlugin
                ? T("3. Talentless Menu: Installiert", "3. Talentless Menu: Installed") + (string.IsNullOrEmpty(st.PluginVersion) ? "" : (" (v" + st.PluginVersion + ")")) + remoteStr
                : T("3. Talentless Menu: Noch nicht installiert", "3. Talentless Menu: Not installed yet") + remoteStr;
            _statusModLbl.ForeColor = st.HasPlugin ? Color.FromArgb(110, 232, 150) : Color.FromArgb(225, 232, 242);
        }

        private void AppendLog(string msg)
        {
            if (InvokeRequired) { Invoke(new Action<string>(AppendLog), msg); return; }
            _logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + Environment.NewLine);
        }

        private void SetProgress(int pct)
        {
            if (InvokeRequired) { Invoke(new Action<int>(SetProgress), pct); return; }
            _progress.Value = Math.Max(0, Math.Min(100, pct));
        }

        private void SetBusy(bool busy)
        {
            if (InvokeRequired) { Invoke(new Action<bool>(SetBusy), busy); return; }
            _busy = busy;
            _installBtn.Enabled = !busy;
            _uninstallBtn.Enabled = !busy;
            _browseBtn.Enabled = !busy;
            _pathBox.Enabled = !busy;
        }

        private void OnBrowseClicked(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = T("Bitte den Wobbly Life Hauptordner auswaehlen (wo Wobbly Life.exe liegt)",
                    "Select your Wobbly Life root folder (containing Wobbly Life.exe)");
                if (!string.IsNullOrEmpty(_gameDir) && Directory.Exists(_gameDir)) fbd.SelectedPath = _gameDir;
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    _pathBox.Text = fbd.SelectedPath;
                }
            }
        }

        private void OnOpenPluginsClicked(object sender, EventArgs e)
        {
            if (!InstallerCore.IsValidWobblyGameDir(_gameDir)) return;
            string pDir = Path.Combine(_gameDir, @"BepInEx\plugins");
            Directory.CreateDirectory(pDir);
            try { Process.Start("explorer.exe", pDir); } catch { }
        }

        private void CheckGitHubVersionAsync()
        {
            Thread t = new Thread(delegate()
            {
                try
                {
                    string json = InstallerCore.HttpGetString(InstallerCore.PluginReleasesApi);
                    string tag, url;
                    InstallerCore.ParseLatestPluginRelease(json, out tag, out url);
                    _latestGitTag = tag;
                    _latestPluginUrl = url;
                    AppendLog("GitHub Latest Release: " + (string.IsNullOrEmpty(tag) ? "none" : tag));
                }
                catch
                {
                    AppendLog(T("Hinweis: GitHub Release noch nicht online oder offline.", "Note: GitHub release not online yet or offline."));
                }
                RefreshStatusLabels();
            });
            t.IsBackground = true;
            t.Start();
        }

        private void RunUninstall()
        {
            if (_busy || !InstallerCore.IsValidWobblyGameDir(_gameDir)) return;
            if (InstallerCore.IsWobblyRunning())
            {
                MessageBox.Show(this, T("Bitte zuerst Wobbly Life schliessen!", "Please close Wobbly Life first!"), "Talentless Menu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string pluginPath = Path.Combine(_gameDir, @"BepInEx\plugins\" + InstallerCore.PluginFileName);
            if (!File.Exists(pluginPath))
            {
                AppendLog(T("TalentlessMenu.dll ist nicht vorhanden.", "TalentlessMenu.dll is not installed."));
                return;
            }
            File.Delete(pluginPath);
            AppendLog(T("Entfernt: ", "Removed: ") + pluginPath);
            RefreshStatusLabels();
        }

        private void RunInstallAsync()
        {
            if (_busy) return;
            if (!InstallerCore.IsValidWobblyGameDir(_gameDir))
            {
                MessageBox.Show(this, T("Kein gueltiger Wobbly Life Ordner ausgewaehlt!", "Please select a valid Wobbly Life folder!"), "Talentless Menu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (InstallerCore.IsWobblyRunning())
            {
                MessageBox.Show(this, T("Bitte zuerst Wobbly Life schliessen, bevor Dateien ersetzt werden.", "Please close Wobbly Life before installing or updating."), "Talentless Menu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);
            SetProgress(5);
            string targetDir = _gameDir;
            bool wantBep = _chkInstallBep.Checked;
            bool keepCfg = _chkKeepCfg.Checked;

            Thread worker = new Thread(delegate()
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "tl_install_" + Guid.NewGuid().ToString("N"));
                try
                {
                    Directory.CreateDirectory(tempDir);
                    InstallState st = InstallerCore.InspectInstallState(targetDir);

                    if (!st.HasBepInEx && wantBep)
                    {
                        AppendLog(T("Suche offizielles BepInEx 5.4 Release...", "Resolving official BepInEx 5.4 release..."));
                        string bepUrl = InstallerCore.BepInExFallbackUrl;
                        try
                        {
                            string bepJson = InstallerCore.HttpGetString(InstallerCore.BepInExReleasesApi);
                            bepUrl = InstallerCore.FindBepInEx54WinX64Url(bepJson);
                        }
                        catch { }
                        string bepZip = Path.Combine(tempDir, "BepInEx.zip");
                        AppendLog(T("Lade BepInEx: ", "Downloading BepInEx: ") + bepUrl);
                        InstallerCore.DownloadFileBounded(bepUrl, bepZip, InstallerCore.MaxDownloadBytes, delegate(int pct) { SetProgress(5 + (pct * 40) / 100); });
                        AppendLog(T("Entpacke BepInEx 5.4...", "Extracting BepInEx 5.4..."));
                        InstallerCore.ExtractZipSafe(bepZip, targetDir, keepCfg, AppendLog);
                    }
                    SetProgress(50);

                    string pluginsDir = Path.Combine(targetDir, @"BepInEx\plugins");
                    Directory.CreateDirectory(pluginsDir);
                    string destDll = Path.Combine(pluginsDir, InstallerCore.PluginFileName);

                    string url = _latestPluginUrl;
                    string tag = _latestGitTag;
                    if (string.IsNullOrEmpty(url))
                    {
                        try
                        {
                            string relJson = InstallerCore.HttpGetString(InstallerCore.PluginReleasesApi);
                            InstallerCore.ParseLatestPluginRelease(relJson, out tag, out url);
                        }
                        catch { }
                    }

                    string localSidecar = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, InstallerCore.PluginFileName);
                    bool hasEmbedded = InstallerCore.HasEmbeddedPlugin();
                    if (InstallerCore.ShouldDownloadRemote(tag, InstallerCore.TargetVersion, hasEmbedded, url))
                    {
                        AppendLog(T("Lade neuere GitHub-Version (" + tag + "): ", "Downloading newer GitHub release (" + tag + "): ") + url);
                        if (url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                        {
                            string modZip = Path.Combine(tempDir, "mod.zip");
                            InstallerCore.DownloadFileBounded(url, modZip, InstallerCore.MaxDownloadBytes, delegate(int pct) { SetProgress(50 + (pct * 40) / 100); });
                            InstallerCore.ExtractZipSafe(modZip, targetDir, keepCfg, AppendLog);
                        }
                        else
                        {
                            string tmpDll = Path.Combine(tempDir, InstallerCore.PluginFileName);
                            InstallerCore.DownloadFileBounded(url, tmpDll, InstallerCore.MaxDownloadBytes, delegate(int pct) { SetProgress(50 + (pct * 40) / 100); });
                            File.Copy(tmpDll, destDll, true);
                        }
                    }
                    else if (hasEmbedded)
                    {
                        AppendLog(T("Entpacke integrierte TalentlessMenu.dll v" + InstallerCore.TargetVersion + " aus All-in-One .exe...",
                            "Extracting built-in TalentlessMenu.dll v" + InstallerCore.TargetVersion + " from All-in-One .exe..."));
                        if (!InstallerCore.ExtractEmbeddedPlugin(destDll))
                        {
                            throw new IOException("Failed to extract embedded " + InstallerCore.PluginFileName);
                        }
                    }
                    else if (File.Exists(localSidecar))
                    {
                        AppendLog(T("Nutze lokale " + InstallerCore.PluginFileName, "Installing local " + InstallerCore.PluginFileName));
                        File.Copy(localSidecar, destDll, true);
                    }
                    else
                    {
                        throw new InvalidOperationException(T("Kein GitHub-Release unter " + InstallerCore.GitHubRepo + " gefunden und keine lokale TalentlessMenu.dll im Installer-Ordner!",
                            "No GitHub release found at " + InstallerCore.GitHubRepo + " and no local TalentlessMenu.dll next to installer!"));
                    }

                    SetProgress(100);
                    string hash = File.Exists(destDll) ? InstallerCore.ComputeSha256(destDll) : "";
                    AppendLog(T("FERTIG! Installiert: ", "DONE! Installed: ") + destDll);
                    AppendLog("SHA256: " + hash);
                    RefreshStatusLabels();
                    Invoke(new Action(delegate()
                    {
                        MessageBox.Show(this, T("Installation erfolgreich! Starte Wobbly Life und druecke F2 (oder Einfg).",
                            "Installation complete! Launch Wobbly Life and press F2 (or Insert)."),
                            "Talentless Menu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                }
                catch (Exception ex)
                {
                    AppendLog("FEHLER / ERROR: " + ex.Message);
                    SetProgress(0);
                    Invoke(new Action(delegate()
                    {
                        MessageBox.Show(this, ex.Message, "Talentless Menu Installer", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
                finally
                {
                    try { Directory.Delete(tempDir, true); } catch { }
                    SetBusy(false);
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
#endif
}
