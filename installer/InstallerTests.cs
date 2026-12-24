using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace TalentlessInstaller
{
    internal static class InstallerTests
    {
        private static int _failures;

        private static void AssertTrue(bool cond, string name)
        {
            if (!cond)
            {
                _failures++;
                Console.WriteLine("FAIL: " + name);
            }
            else
            {
                Console.WriteLine("PASS: " + name);
            }
        }

        private static void AssertEqual(string expected, string actual, string name)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                _failures++;
                Console.WriteLine("FAIL: " + name + " | expected='" + (expected ?? "<null>") + "' actual='" + (actual ?? "<null>") + "'");
            }
            else
            {
                Console.WriteLine("PASS: " + name);
            }
        }

        private static void AssertEqualInt(int expected, int actual, string name)
        {
            if (expected != actual)
            {
                _failures++;
                Console.WriteLine("FAIL: " + name + " | expected=" + expected + " actual=" + actual);
            }
            else
            {
                Console.WriteLine("PASS: " + name);
            }
        }

        public static int Main()
        {
            TestAllowedGitHubUrls();
            TestZipSlipProtection();
            TestVdfParser();
            TestSemVerCompare();
            TestGitHubAssetSelection();
            TestSafeZipExtractionIntegration();

            Console.WriteLine("Summary Failures: " + _failures);
            return _failures == 0 ? 0 : 1;
        }

        private static void TestAllowedGitHubUrls()
        {
            AssertTrue(InstallerCore.IsAllowedGitHubUrl("https://github.com/TalentlessWobbly/TalentlessMenu/releases/latest"), "github_https_ok");
            AssertTrue(InstallerCore.IsAllowedGitHubUrl("https://api.github.com/repos/BepInEx/BepInEx/releases"), "api_github_ok");
            AssertTrue(InstallerCore.IsAllowedGitHubUrl("https://objects.githubusercontent.com/github-production-release-asset/123.dll"), "objects_githubusercontent_ok");
            AssertTrue(!InstallerCore.IsAllowedGitHubUrl("http://github.com/foo/bar"), "http_rejected");
            AssertTrue(!InstallerCore.IsAllowedGitHubUrl("https://evilgithub.com/TalentlessMenu.dll"), "spoof_domain_rejected");
            AssertTrue(!InstallerCore.IsAllowedGitHubUrl("https://github.com.attacker.tld/file.dll"), "suffix_spoof_rejected");
            AssertTrue(!InstallerCore.IsAllowedGitHubUrl(""), "empty_url_rejected");
            AssertTrue(!InstallerCore.IsAllowedGitHubUrl(null), "null_url_rejected");
        }

        private static void TestZipSlipProtection()
        {
            string root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "wl_zip_root"));
            string outPath;
            AssertTrue(InstallerCore.IsSafeZipDestination(root, "BepInEx/plugins/TalentlessMenu.dll", out outPath), "normal_zip_entry_allowed");
            AssertTrue(!InstallerCore.IsSafeZipDestination(root, "../../Windows/System32/evil.dll", out outPath), "parent_traversal_blocked");
            AssertTrue(!InstallerCore.IsSafeZipDestination(root, "..\\wl_zip_root_sibling\\evil.dll", out outPath), "sibling_prefix_traversal_blocked");
            AssertTrue(!InstallerCore.IsSafeZipDestination(root, "C:\\Windows\\win.ini", out outPath), "rooted_path_blocked");
            AssertTrue(!InstallerCore.IsSafeZipDestination(root, "", out outPath), "empty_entry_blocked");
        }

        private static void TestVdfParser()
        {
            string vdf = "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"\n\t}\n}";
            List<string> libs = InstallerCore.ParseSteamLibraryPaths(vdf);
            AssertEqualInt(2, libs.Count, "vdf_parsed_two_paths");
            AssertEqual(@"C:\Program Files (x86)\Steam", libs[0], "vdf_unescaped_first");
            AssertEqual(@"D:\SteamLibrary", libs[1], "vdf_unescaped_second");
            AssertEqualInt(0, InstallerCore.ParseSteamLibraryPaths(null).Count, "vdf_null_safe");
        }

        private static void TestSemVerCompare()
        {
            AssertEqualInt(1, InstallerCore.CompareSemVer("v1.0.1", "1.0.0"), "semver_patch_greater");
            AssertEqualInt(-1, InstallerCore.CompareSemVer("1.0.0", "1.2.0"), "semver_minor_less");
            AssertEqualInt(0, InstallerCore.CompareSemVer("V1.0.0-beta1", "1.0.0"), "semver_prerelease_base_equal");
            AssertEqualInt(1, InstallerCore.CompareSemVer("2.1.0", "v1.9.9"), "semver_major_greater");
            AssertTrue(!InstallerCore.ShouldDownloadRemote("v1.0.0", "1.0.0", true, "https://github.com/a/b.dll"), "embedded_skips_same_version_download");
            AssertTrue(InstallerCore.ShouldDownloadRemote("v1.0.1", "1.0.0", true, "https://github.com/a/b.dll"), "embedded_downloads_newer_remote");
            AssertTrue(InstallerCore.ShouldDownloadRemote("v1.0.0", "1.0.0", false, "https://github.com/a/b.dll"), "non_embedded_always_downloads");
            AssertTrue(!InstallerCore.ShouldDownloadRemote("v1.0.1", "1.0.0", true, ""), "empty_url_never_downloads");
        }

        private static void TestGitHubAssetSelection()
        {
            string releasesJson = "["
                + "{\"tag_name\":\"v6.0.0-pre.2\",\"prerelease\":true,\"assets\":[{\"name\":\"BepInEx-Unity.Mono-win-x64-6.0.0.zip\",\"browser_download_url\":\"https://github.com/BepInEx/BepInEx/releases/download/v6.0.0-pre.2/BepInEx-Unity.Mono-win-x64-6.0.0.zip\"}]},"
                + "{\"tag_name\":\"v5.4.23.5\",\"prerelease\":false,\"assets\":[{\"name\":\"BepInEx_win_x86_5.4.23.5.zip\",\"browser_download_url\":\"https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x86_5.4.23.5.zip\"},{\"name\":\"BepInEx_win_x64_5.4.23.5.zip\",\"browser_download_url\":\"https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x64_5.4.23.5.zip\"}]}"
                + "]";
            string bepUrl = InstallerCore.FindBepInEx54WinX64Url(releasesJson);
            AssertEqual("https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x64_5.4.23.5.zip", bepUrl, "selects_bepinex_54_x64");

            string altJson = "[{\"tag_name\":\"v5.4.21\",\"assets\":[{\"browser_download_url\":\"https://github.com/BepInEx/BepInEx/releases/download/v5.4.21/BepInEx_x64_5.4.21.0.zip\"}]}]";
            AssertEqual("https://github.com/BepInEx/BepInEx/releases/download/v5.4.21/BepInEx_x64_5.4.21.0.zip", InstallerCore.FindBepInEx54WinX64Url(altJson), "selects_bepinex_54_legacy_x64");

            string pluginReleaseJson = "{\"tag_name\":\"v1.0.0\",\"assets\":["
                + "{\"name\":\"TalentlessMenu_Installer.exe\",\"browser_download_url\":\"https://github.com/TalentlessWobbly/TalentlessMenu/releases/download/v1.0.0/TalentlessMenu_Installer.exe\"},"
                + "{\"name\":\"TalentlessMenu.dll\",\"browser_download_url\":\"https://github.com/TalentlessWobbly/TalentlessMenu/releases/download/v1.0.0/TalentlessMenu.dll\"}"
                + "]}";
            string tag;
            string url;
            InstallerCore.ParseLatestPluginRelease(pluginReleaseJson, out tag, out url);
            AssertEqual("v1.0.0", tag, "plugin_tag_parsed");
            AssertEqual("https://github.com/TalentlessWobbly/TalentlessMenu/releases/download/v1.0.0/TalentlessMenu.dll", url, "plugin_dll_asset_selected");
        }

        private static void TestSafeZipExtractionIntegration()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "tl_test_" + Guid.NewGuid().ToString("N"));
            string zipPath = Path.Combine(tempDir, "bundle.zip");
            string extractDir = Path.Combine(tempDir, "game");
            Directory.CreateDirectory(tempDir);
            Directory.CreateDirectory(extractDir);
            try
            {
                string cfgDir = Path.Combine(extractDir, "BepInEx\\config");
                Directory.CreateDirectory(cfgDir);
                string cfgFile = Path.Combine(cfgDir, "user.cfg");
                File.WriteAllText(cfgFile, "KEEP_ME");

                using (ZipArchive za = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                {
                    ZipArchiveEntry e1 = za.CreateEntry("winhttp.dll");
                    using (StreamWriter w = new StreamWriter(e1.Open())) w.Write("NEW_WINHTTP");
                    ZipArchiveEntry e2 = za.CreateEntry("BepInEx/config/user.cfg");
                    using (StreamWriter w = new StreamWriter(e2.Open())) w.Write("OVERWRITE");
                    ZipArchiveEntry e3 = za.CreateEntry("../../outside.txt");
                    using (StreamWriter w = new StreamWriter(e3.Open())) w.Write("BAD");
                }

                bool skippedBad = false;
                try
                {
                    InstallerCore.ExtractZipSafe(zipPath, extractDir, true, delegate(string msg) { });
                }
                catch (InvalidDataException)
                {
                    skippedBad = true;
                }
                AssertTrue(skippedBad, "zip_slip_entry_throws_InvalidDataException");
                AssertTrue(!File.Exists(Path.Combine(tempDir, "outside.txt")), "zip_slip_did_not_write_outside");
                AssertEqual("KEEP_ME", File.ReadAllText(cfgFile), "existing_config_preserved");
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }
    }
}
