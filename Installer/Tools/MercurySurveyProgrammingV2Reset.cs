using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MercurySurveyProgrammingV2Reset
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var result = MessageBox.Show(
                "This will reset Mercury Survey Programming for the current Windows user.\n\n" +
                "It will close running Mercury Survey Programming processes and remove:\n" +
                "- Installed app folders\n" +
                "- Saved settings, login credentials, GitHub tokens, and logs\n" +
                "- Start Menu/Desktop shortcuts\n" +
                "- Add/Remove Programs entries\n\n" +
                "It will NOT delete Dropbox/project/survey folders.\n\n" +
                "Continue?",
                "Reset Mercury Survey Programming",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (result != DialogResult.Yes)
            {
                return;
            }

            var log = new List<string>();
            try
            {
                Reset(log);
                MessageBox.Show(
                    "Reset completed.\n\nThe next install/run should behave like a fresh first run.",
                    "Reset Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                var logPath = WriteLog(log, ex);
                MessageBox.Show(
                    "Reset finished with an error.\n\n" + ex.Message + "\n\nLog:\n" + logPath,
                    "Reset Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private static void Reset(List<string> log)
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var roamingAppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var currentExe = Application.ExecutablePath;

            var directories = new[]
            {
                Path.Combine(localAppData, "Programs", "Mercury Survey Programming V2"),
                Path.Combine(localAppData, "Programs", "Mercury Survey Programming"),
                Path.Combine(localAppData, "Mercury Survey Programming V2"),
                Path.Combine(localAppData, "Mercury Survey Programming"),
                Path.Combine(localAppData, "DownloadRepoShell"),
                Path.Combine(roamingAppData, "Mercury Survey Programming V2"),
                Path.Combine(roamingAppData, "Mercury Survey Programming"),
                Path.Combine(roamingAppData, "Microsoft", "Windows", "Start Menu", "Programs", "Mercury Survey Programming V2"),
                Path.Combine(roamingAppData, "Microsoft", "Windows", "Start Menu", "Programs", "Mercury Survey Programming")
            };

            StopMercuryProcesses(log, currentExe);

            DeleteRegistryKey(log, Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Mercury Survey Programming V2");
            DeleteRegistryKey(log, Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Mercury Survey Programming");
            DeleteRegistryKey(log, Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DownloadRepoShell");
            DeleteRegistryKey(log, Registry.CurrentUser, @"Software\Mercury Survey Programming V2");
            DeleteRegistryKey(log, Registry.CurrentUser, @"Software\Mercury Survey Programming");
            DeleteRegistryKey(log, Registry.CurrentUser, @"Software\DownloadRepoShell");

            DeleteFile(log, Path.Combine(desktop, "Mercury Survey Programming V2.lnk"));
            DeleteFile(log, Path.Combine(desktop, "Mercury Survey Programming.lnk"));
            DeleteFile(log, Path.Combine(userProfile, "Desktop", "Mercury Survey Programming V2.lnk"));
            DeleteFile(log, Path.Combine(userProfile, "Desktop", "Mercury Survey Programming.lnk"));

            foreach (var directory in directories.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (IsSelfInsideDirectory(currentExe, directory))
                {
                    log.Add("Skipped current reset utility directory: " + directory);
                    continue;
                }

                DeleteDirectory(log, directory);
            }
        }

        private static void StopMercuryProcesses(List<string> log, string currentExe)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Mercury Survey Programming V2",
                "Mercury Survey Programming",
                "DownloadRepoShell"
            };

            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    if (process.Id == Process.GetCurrentProcess().Id)
                    {
                        continue;
                    }

                    var processName = process.ProcessName;
                    if (!names.Contains(processName))
                    {
                        continue;
                    }

                    var path = SafeProcessPath(process);
                    if (!string.IsNullOrWhiteSpace(path) && string.Equals(path, currentExe, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    process.Kill();
                    process.WaitForExit(5000);
                    log.Add("Stopped process: " + processName + " " + process.Id.ToString());
                }
                catch (Exception ex)
                {
                    log.Add("Could not stop process " + SafeProcessName(process) + ": " + ex.Message);
                }
            }
        }

        private static string SafeProcessPath(Process process)
        {
            try { return process.MainModule != null ? process.MainModule.FileName : string.Empty; }
            catch { return string.Empty; }
        }

        private static string SafeProcessName(Process process)
        {
            try { return process.ProcessName; }
            catch { return "unknown"; }
        }

        private static void DeleteRegistryKey(List<string> log, RegistryKey root, string subKey)
        {
            try
            {
                root.DeleteSubKeyTree(subKey, false);
                log.Add("Deleted registry key: HKCU\\" + subKey);
            }
            catch (Exception ex)
            {
                log.Add("Could not delete registry key HKCU\\" + subKey + ": " + ex.Message);
            }
        }

        private static void DeleteFile(List<string> log, string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return;
                }

                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
                log.Add("Deleted file: " + path);
            }
            catch (Exception ex)
            {
                log.Add("Could not delete file " + path + ": " + ex.Message);
            }
        }

        private static void DeleteDirectory(List<string> log, string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    return;
                }

                foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                {
                    try { File.SetAttributes(file, FileAttributes.Normal); }
                    catch { }
                }

                Directory.Delete(path, true);
                log.Add("Deleted directory: " + path);
            }
            catch (Exception ex)
            {
                log.Add("Could not delete directory " + path + ": " + ex.Message);
            }
        }

        private static bool IsSelfInsideDirectory(string currentExe, string directory)
        {
            if (string.IsNullOrWhiteSpace(currentExe) || string.IsNullOrWhiteSpace(directory))
            {
                return false;
            }

            try
            {
                var fullExe = Path.GetFullPath(currentExe).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var fullDir = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                return fullExe.StartsWith(fullDir, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static string WriteLog(List<string> log, Exception ex)
        {
            var path = Path.Combine(Path.GetTempPath(), "MercurySurveyProgrammingV2Reset.log");
            try
            {
                var lines = new List<string>();
                lines.Add("Mercury Survey Programming V2 Reset");
                lines.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                lines.AddRange(log);
                if (ex != null)
                {
                    lines.Add(ex.ToString());
                }

                File.WriteAllLines(path, lines.ToArray());
            }
            catch
            {
            }

            return path;
        }
    }
}
