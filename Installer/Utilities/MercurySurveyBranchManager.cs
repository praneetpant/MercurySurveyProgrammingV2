using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MercurySurveyBranchManager
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            SharedConfig config;
            try { config = SharedConfig.Load(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            using (var login = new LoginForm(config))
            {
                if (login.ShowDialog() != DialogResult.OK) return;
                Application.Run(new BranchManagerForm(config, login.Username));
            }
        }
    }

    sealed class LoginForm : Form
    {
        readonly SharedConfig _config;
        readonly TextBox _user = new TextBox();
        readonly TextBox _password = new TextBox();
        readonly Button _login = new Button();
        readonly Label _status = new Label();
        public string Username { get; private set; }

        public LoginForm(SharedConfig config)
        {
            _config = config;
            Text = "Mercury Survey Branch Manager Login";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(520, 230);
            Controls.Add(new Label { Text = "Mercury Survey Branch Manager", Font = new Font(Font.FontFamily, 14, FontStyle.Bold), Location = new Point(22, 18), AutoSize = true });
            Controls.Add(new Label { Text = "Username", Location = new Point(28, 76), Size = new Size(90, 24) });
            _user.Location = new Point(128, 72); _user.Size = new Size(350, 24); Controls.Add(_user);
            Controls.Add(new Label { Text = "Password", Location = new Point(28, 112), Size = new Size(90, 24) });
            _password.Location = new Point(128, 108); _password.Size = new Size(350, 24); _password.UseSystemPasswordChar = true; Controls.Add(_password);
            _login.Text = "Login"; _login.Location = new Point(308, 162); _login.Size = new Size(80, 30); _login.Click += async (s, e) => await TryLoginAsync(); Controls.Add(_login);
            var cancel = new Button { Text = "Cancel", Location = new Point(398, 162), Size = new Size(80, 30) }; cancel.Click += (s, e) => Close(); Controls.Add(cancel);
            _status.Location = new Point(28, 198); _status.Size = new Size(450, 24); _status.ForeColor = Color.DimGray; Controls.Add(_status);
            AcceptButton = _login; CancelButton = cancel;
        }

        async Task TryLoginAsync()
        {
            var username = (_user.Text ?? string.Empty).Trim();
            if (username.Length == 0) { MessageBox.Show(this, "Enter username.", "Login Required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            _login.Enabled = false; _status.Text = "Checking super user access...";
            try
            {
                var superUsers = await GithubClient.DownloadStringArrayAsync(_config.RepositoryUrl, _config.SharedBranch, _config.Token, "superusers.json");
                if (superUsers.Count > 0 && !superUsers.Any(u => string.Equals(u, username, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show(this, "This username is not listed as a super user.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Username = username;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not validate super user access.\r\n\r\n" + ex.Message, "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { _login.Enabled = true; _status.Text = string.Empty; }
        }
    }

    sealed class BranchManagerForm : Form
    {
        readonly SharedConfig _config;
        readonly string _username;
        readonly ListBox _branches = new ListBox();
        readonly Button _delete = new Button();
        readonly Label _status = new Label();
        static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "main", "master", "shared", "shared-branch" };

        public BranchManagerForm(SharedConfig config, string username)
        {
            _config = config; _username = username;
            Text = "Mercury Survey Branch Manager";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 500);
            Controls.Add(new Label { Text = "Mercury Survey Branch Manager", Font = new Font(Font.FontFamily, 16, FontStyle.Bold), Location = new Point(26, 24), AutoSize = true });
            Controls.Add(new Label { Text = "Repository: " + _config.RepositoryUrl + "    Logged in: " + _username, Location = new Point(28, 82), Size = new Size(690, 24) });
            Controls.Add(new Label { Text = "Repository Branches", Location = new Point(28, 128), Size = new Size(240, 24) });
            _branches.Location = new Point(28, 156); _branches.Size = new Size(470, 255); _branches.SelectedIndexChanged += (s, e) => UpdateDeleteButton(); Controls.Add(_branches);
            var refresh = new Button { Text = "Refresh", Location = new Point(530, 156), Size = new Size(180, 34) }; refresh.Click += async (s, e) => await RefreshBranchesAsync(); Controls.Add(refresh);
            _delete.Text = "Delete Selected Branch"; _delete.Location = new Point(530, 206); _delete.Size = new Size(180, 34); _delete.Click += async (s, e) => await DeleteSelectedBranchAsync(); Controls.Add(_delete);
            _status.Location = new Point(28, 430); _status.Size = new Size(680, 26); _status.ForeColor = Color.DimGray; Controls.Add(_status);
            Shown += async (s, e) => await RefreshBranchesAsync();
        }

        async Task RefreshBranchesAsync()
        {
            Toggle(false); _status.ForeColor = Color.DimGray; _status.Text = "Loading branches from GitHub...";
            try
            {
                var branches = await GithubClient.ListBranchesAsync(_config.RepositoryUrl, _config.Token);
                _branches.Items.Clear();
                foreach (var branch in branches.OrderBy(b => Protected.Contains(b) ? 0 : 1).ThenBy(b => b, StringComparer.OrdinalIgnoreCase)) _branches.Items.Add(branch);
                _status.Text = "Loaded " + branches.Count + " branch(es). Protected branches cannot be deleted.";
            }
            catch (Exception ex) { _status.ForeColor = Color.Firebrick; _status.Text = ex.Message; MessageBox.Show(this, ex.Message, "Refresh Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            finally { Toggle(true); UpdateDeleteButton(); }
        }

        async Task DeleteSelectedBranchAsync()
        {
            var branch = _branches.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(branch)) return;
            if (Protected.Contains(branch)) { MessageBox.Show(this, "This branch is protected and cannot be deleted.", "Protected Branch", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Delete branch '" + branch + "' from GitHub and remove it from shared template configuration?", "Delete Branch", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            Toggle(false); _status.ForeColor = Color.DimGray; _status.Text = "Deleting branch " + branch + "...";
            try
            {
                await GithubClient.DeleteBranchAsync(_config.RepositoryUrl, _config.Token, branch);
                await RemoveTemplateMetadataAsync(branch);
                _status.ForeColor = Color.ForestGreen;
                _status.Text = "Deleted branch and shared template metadata: " + branch;
                await RefreshBranchesAsync();
            }
            catch (Exception ex) { _status.ForeColor = Color.Firebrick; _status.Text = ex.Message; MessageBox.Show(this, ex.Message, "Delete Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            finally { Toggle(true); UpdateDeleteButton(); }
        }

        async Task RemoveTemplateMetadataAsync(string branch)
        {
            string json;
            try { json = await GithubClient.DownloadTextFileAsync(_config.RepositoryUrl, _config.SharedBranch, _config.Token, "repositories.json"); }
            catch { return; }
            if (string.IsNullOrWhiteSpace(json)) return;
            var serializer = new JavaScriptSerializer();
            var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return;
            var key = SharedConfig.NormalizeKey(branch);
            foreach (var mapObj in root.Values.OfType<Dictionary<string, object>>())
            {
                var removeKeys = mapObj.Keys.Where(k => string.Equals(SharedConfig.NormalizeKey(k), key, StringComparison.OrdinalIgnoreCase)).ToList();
                foreach (var rk in removeKeys) mapObj.Remove(rk);
                object deletedObj;
                if (mapObj.TryGetValue("deletedTemplates", out deletedObj))
                {
                    var arr = deletedObj as object[];
                    if (arr != null)
                        mapObj["deletedTemplates"] = arr.Where(x => !string.Equals(SharedConfig.NormalizeKey(Convert.ToString(x)), key, StringComparison.OrdinalIgnoreCase)).ToArray();
                }
            }
            var updated = serializer.Serialize(root);
            await GithubClient.UploadTextFileAsync(_config.RepositoryUrl, _config.SharedBranch, _config.Token, "repositories.json", PrettyJson(updated), "Remove deleted template branch metadata");
        }

        static string PrettyJson(string compact)
        {
            var indent = 0; var quoted = false; var sb = new StringBuilder();
            for (int i = 0; i < compact.Length; i++)
            {
                var ch = compact[i];
                if (ch == '\"' && (i == 0 || compact[i - 1] != '\\')) quoted = !quoted;
                if (!quoted && (ch == '{' || ch == '[')) { sb.Append(ch).AppendLine(); sb.Append(new string(' ', ++indent * 2)); }
                else if (!quoted && (ch == '}' || ch == ']')) { sb.AppendLine(); sb.Append(new string(' ', --indent * 2)).Append(ch); }
                else if (!quoted && ch == ',') { sb.Append(ch).AppendLine(); sb.Append(new string(' ', indent * 2)); }
                else if (!quoted && ch == ':') sb.Append(": ");
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        void Toggle(bool enabled) { foreach (Control c in Controls) c.Enabled = enabled; }
        void UpdateDeleteButton() { var b = _branches.SelectedItem as string; _delete.Enabled = !string.IsNullOrWhiteSpace(b) && !Protected.Contains(b); }
    }

    sealed class SharedConfig
    {
        public string RepositoryUrl;
        public string Token;
        public string SharedBranch = "shared-branch";
        const string Prefix = "shared:v1:";

        public static SharedConfig Load()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "repositories.json");
            if (!File.Exists(path)) throw new InvalidOperationException("repositories.json was not found beside the EXE.");
            var serializer = new JavaScriptSerializer();
            var root = serializer.DeserializeObject(File.ReadAllText(path)) as Dictionary<string, object>;
            if (root == null) throw new InvalidOperationException("repositories.json could not be read.");
            foreach (var entry in root.Values.OfType<Dictionary<string, object>>())
            {
                var repo = GetString(entry, "repositoryUrl");
                if (string.IsNullOrWhiteSpace(repo)) repo = GetString(entry, "masterRepositoryUrl");
                var token = GetString(entry, "githubToken");
                if (string.IsNullOrWhiteSpace(token)) token = Unprotect(GetString(entry, "githubTokenEncrypted"));
                if (!string.IsNullOrWhiteSpace(repo) && !string.IsNullOrWhiteSpace(token)) return new SharedConfig { RepositoryUrl = repo.Trim(), Token = token.Trim() };
            }
            throw new InvalidOperationException("repositories.json does not contain a master repository URL and token.");
        }

        static string GetString(Dictionary<string, object> map, string key) { object value; return map.TryGetValue(key, out value) ? Convert.ToString(value) : string.Empty; }
        static string Unprotect(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var text = value.Trim();
            if (text.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) text = text.Substring(Prefix.Length);
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text), Encoding.UTF8.GetBytes("Mercury Survey Programming shared repository token configuration"), DataProtectionScope.CurrentUser)); }
            catch { return string.Empty; }
        }
        public static string NormalizeKey(string value)
        {
            var cleaned = (value ?? string.Empty).Trim().ToLowerInvariant();
            var sb = new StringBuilder();
            foreach (var ch in cleaned) if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            return sb.ToString();
        }
    }

    static class GithubClient
    {
        static HttpClient Client(string token)
        {
            var c = new HttpClient();
            c.DefaultRequestHeaders.UserAgent.ParseAdd("MercurySurveyBranchManager/2.0");
            c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            if (!string.IsNullOrWhiteSpace(token)) c.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            return c;
        }
        static Tuple<string,string> ParseRepo(string url)
        {
            var u = url.Trim().TrimEnd('/'); if (u.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) u = u.Substring(0, u.Length - 4);
            var parts = u.Split('/'); if (parts.Length < 2) throw new InvalidOperationException("Invalid repository URL.");
            return Tuple.Create(parts[parts.Length - 2], parts[parts.Length - 1]);
        }
        public static async Task<List<string>> ListBranchesAsync(string repoUrl, string token)
        {
            var repo = ParseRepo(repoUrl); var result = new List<string>();
            using (var c = Client(token))
            {
                for (var page = 1; page <= 20; page++)
                {
                    var res = await c.GetAsync("https://api.github.com/repos/" + repo.Item1 + "/" + repo.Item2 + "/branches?per_page=100&page=" + page);
                    var text = await res.Content.ReadAsStringAsync(); if (!res.IsSuccessStatusCode) throw new InvalidOperationException("GitHub branch list failed: HTTP " + (int)res.StatusCode + " " + text);
                    var arr = new JavaScriptSerializer().DeserializeObject(text) as object[]; if (arr == null || arr.Length == 0) break;
                    foreach (Dictionary<string, object> item in arr) { object n; if (item.TryGetValue("name", out n)) result.Add(Convert.ToString(n)); }
                    if (arr.Length < 100) break;
                }
            }
            return result;
        }
        public static async Task DeleteBranchAsync(string repoUrl, string token, string branch)
        {
            var repo = ParseRepo(repoUrl); using (var c = Client(token))
            { var res = await c.DeleteAsync("https://api.github.com/repos/" + repo.Item1 + "/" + repo.Item2 + "/git/refs/heads/" + Uri.EscapeDataString(branch)); var text = await res.Content.ReadAsStringAsync(); if (!res.IsSuccessStatusCode && res.StatusCode != HttpStatusCode.NotFound) throw new InvalidOperationException("GitHub branch delete failed: HTTP " + (int)res.StatusCode + " " + text); }
        }
        public static async Task<List<string>> DownloadStringArrayAsync(string repoUrl, string branch, string token, string path)
        {
            var text = await DownloadTextFileAsync(repoUrl, branch, token, path); if (string.IsNullOrWhiteSpace(text)) return new List<string>();
            var arr = new JavaScriptSerializer().DeserializeObject(text) as object[]; return arr == null ? new List<string>() : arr.Select(Convert.ToString).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        }
        public static async Task<string> DownloadTextFileAsync(string repoUrl, string branch, string token, string path)
        {
            var repo = ParseRepo(repoUrl); using (var c = Client(token))
            { var res = await c.GetAsync("https://api.github.com/repos/" + repo.Item1 + "/" + repo.Item2 + "/contents/" + path + "?ref=" + Uri.EscapeDataString(branch)); var text = await res.Content.ReadAsStringAsync(); if (res.StatusCode == HttpStatusCode.NotFound) return string.Empty; if (!res.IsSuccessStatusCode) throw new InvalidOperationException("GitHub file download failed: HTTP " + (int)res.StatusCode + " " + text); var obj = new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>; var content = Convert.ToString(obj["content"]).Replace("\n", ""); return Encoding.UTF8.GetString(Convert.FromBase64String(content)); }
        }
        public static async Task UploadTextFileAsync(string repoUrl, string branch, string token, string path, string text, string message)
        {
            var repo = ParseRepo(repoUrl); string sha = null; using (var c = Client(token))
            {
                var existing = await c.GetAsync("https://api.github.com/repos/" + repo.Item1 + "/" + repo.Item2 + "/contents/" + path + "?ref=" + Uri.EscapeDataString(branch));
                if (existing.IsSuccessStatusCode) { var obj = new JavaScriptSerializer().DeserializeObject(await existing.Content.ReadAsStringAsync()) as Dictionary<string, object>; object s; if (obj != null && obj.TryGetValue("sha", out s)) sha = Convert.ToString(s); }
                var body = new Dictionary<string, object> { { "message", message }, { "branch", branch }, { "content", Convert.ToBase64String(Encoding.UTF8.GetBytes(text)) } }; if (!string.IsNullOrWhiteSpace(sha)) body["sha"] = sha;
                var res = await c.PutAsync("https://api.github.com/repos/" + repo.Item1 + "/" + repo.Item2 + "/contents/" + path, new StringContent(new JavaScriptSerializer().Serialize(body), Encoding.UTF8, "application/json"));
                var response = await res.Content.ReadAsStringAsync(); if (!res.IsSuccessStatusCode) throw new InvalidOperationException("GitHub file upload failed: HTTP " + (int)res.StatusCode + " " + response);
            }
        }
    }
}
