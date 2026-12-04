using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MercurySurveyProgrammingV2Reset
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (MessageBox.Show("This will close Mercury Survey Programming V2 and clear local user settings/cache. Installed app files and bundled repositories.json will be kept. Continue?", "Mercury Survey Programming V2 Reset", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                StopByName("Mercury Survey Programming V2");
                StopByName("Mercury Survey Branch Manager");
                DeleteDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mercury Survey Programming V2"));
                DeleteDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mercury Survey Programming"));
                DeleteDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DownloadRepoShell"));
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software", true))
                {
                    if (key != null)
                    {
                        try { key.DeleteSubKeyTree("Mercury Survey Programming V2", false); } catch { }
                        try { key.DeleteSubKeyTree("Mercury Survey Programming", false); } catch { }
                        try { key.DeleteSubKeyTree("DownloadRepoShell", false); } catch { }
                    }
                }
                MessageBox.Show("Reset completed. Next app run will recreate local settings from the installed configuration.", "Mercury Survey Programming V2 Reset", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Reset Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
        static void StopByName(string name) { foreach (var p in Process.GetProcessesByName(name)) { try { p.Kill(); p.WaitForExit(3000); } catch { } } }
        static void DeleteDirectory(string path) { if (Directory.Exists(path)) Directory.Delete(path, true); }
    }
}
