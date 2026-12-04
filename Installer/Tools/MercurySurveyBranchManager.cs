using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MercurySurveyBranchManager
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            RepoConfig config;
            try
            {
                config = RepoConfig.Load();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var loginForm = new LoginForm(config))
            {
                if (loginForm.ShowDialog() != DialogResult.OK)
                {
                    return;
                }

                Application.Run(new BranchManagerForm(config, loginForm.Username));
            }
        }
    }

    internal sealed class LoginForm : Form
    {
        private readonly RepoConfig _config;
        private readonly ComboBox _serverComboBox = new ComboBox();
        private readonly TextBox _usernameTextBox = new TextBox();
        private readonly TextBox _passwordTextBox = new TextBox();
        private readonly Button _loginButton = new Button();
        private readonly Button _exitButton = new Button();
        private readonly Label _statusLabel = new Label();
        private readonly ProgressBar _progressBar = new ProgressBar();

        public string Username { get; private set; }

        public LoginForm(RepoConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;
            Text = "Dimensions Login";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(470, 268);
            Font = new Font("Segoe UI", 9F);

            var title = new Label { Text = "Dimensions Login", Font = new Font(Font.FontFamily, 14F, FontStyle.Bold), Location = new Point(22, 18), Size = new Size(300, 34) };
            var serverLabel = new Label { Text = "Server", Location = new Point(24, 66), AutoSize = true };
            _serverComboBox.Location = new Point(124, 62);
            _serverComboBox.Size = new Size(320, 24);
            _serverComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _serverComboBox.Items.Add(_config.DimensionsUrl);
            _serverComboBox.SelectedIndex = 0;

            var usernameLabel = new Label { Text = "Username", Location = new Point(24, 104), AutoSize = true };
            _usernameTextBox.Location = new Point(124, 100);
            _usernameTextBox.Size = new Size(320, 24);

            var passwordLabel = new Label { Text = "Password", Location = new Point(24, 142), AutoSize = true };
            _passwordTextBox.Location = new Point(124, 138);
            _passwordTextBox.Size = new Size(320, 24);
            _passwordTextBox.UseSystemPasswordChar = true;

            _statusLabel.Location = new Point(24, 174);
            _statusLabel.Size = new Size(420, 28);
            _statusLabel.ForeColor = Color.Firebrick;

            _progressBar.Location = new Point(24, 204);
            _progressBar.Size = new Size(420, 12);
            _progressBar.Style = ProgressBarStyle.Marquee;
            _progressBar.Visible = false;

            _exitButton.Text = "Exit";
            _exitButton.Location = new Point(260, 226);
            _exitButton.Size = new Size(86, 30);
            _exitButton.Click += (sender, args) => Close();

            _loginButton.Text = "Login";
            _loginButton.Location = new Point(358, 226);
            _loginButton.Size = new Size(86, 30);
            _loginButton.Click += async (sender, args) => await TryLoginAsync();

            AcceptButton = _loginButton;
            CancelButton = _exitButton;
            Controls.AddRange(new Control[] { title, serverLabel, _serverComboBox, usernameLabel, _usernameTextBox, passwordLabel, _passwordTextBox, _statusLabel, _progressBar, _exitButton, _loginButton });
        }

        private async Task TryLoginAsync()
        {
            var username = _usernameTextBox.Text.Trim();
            var password = _passwordTextBox.Text;
            if (string.IsNullOrWhiteSpace(username))
            {
                ShowLoginFailure("Username is required.");
                _usernameTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowLoginFailure("Password is required.");
                _passwordTextBox.Focus();
                return;
            }

            ToggleInputs(false);
            SetStatus("Authorizing...", false);
            try
            {
                await DimensionsLogin.ValidateAsync(_config.DimensionsUrl, username, password);
                var superUsers = await LoadSuperUsersAsync();
                if (!superUsers.Contains(username))
                {
                    throw new UnauthorizedAccessException("This login is not listed as a superuser.");
                }

                Username = username;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowLoginFailure(ex.Message);
            }
            catch (Exception ex)
            {
                ShowLoginFailure(ex.Message);
            }
        }

        private async Task<HashSet<string>> LoadSuperUsersAsync()
        {
            var users = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "praneetp" };
            var json = await GithubClient.DownloadTextFileAsync(_config.RepositoryUrl, "shared-branch", "superusers.json", _config.Token);
            if (string.IsNullOrWhiteSpace(json))
            {
                return users;
            }

            var serializer = new JavaScriptSerializer();
            var values = serializer.Deserialize<object[]>(json);
            if (values == null)
            {
                return users;
            }

            foreach (var value in values)
            {
                var user = Convert.ToString(value).Trim();
                if (!string.IsNullOrWhiteSpace(user))
                {
                    users.Add(user);
                }
            }

            return users;
        }

        private void ShowLoginFailure(string message)
        {
            SetStatus(message, true);
            MessageBox.Show(this, message, "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ToggleInputs(true);
            _passwordTextBox.SelectAll();
            _passwordTextBox.Focus();
        }

        private void ToggleInputs(bool enabled)
        {
            _serverComboBox.Enabled = enabled;
            _usernameTextBox.Enabled = enabled;
            _passwordTextBox.Enabled = enabled;
            _loginButton.Enabled = enabled;
            _exitButton.Enabled = true;
            _progressBar.Visible = !enabled;
        }

        private void SetStatus(string text, bool isError)
        {
            _statusLabel.ForeColor = isError ? Color.Firebrick : Color.DimGray;
            _statusLabel.Text = text ?? string.Empty;
        }
    }

    internal static class DimensionsLogin
    {
        private static readonly HttpClient Http = new HttpClient();

        public static async Task ValidateAsync(string dimensionsUrl, string username, string password)
        {
            Uri uri;
            if (!Uri.TryCreate(dimensionsUrl, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException("Dimensions URL must be an absolute HTTP or HTTPS URL.");
            }

            var fields = new Dictionary<string, string> { { "username", username }, { "password", password } };
            using (var content = new FormUrlEncodedContent(fields))
            using (var response = await Http.PostAsync(uri, content))
            {
                if (response.IsSuccessStatusCode)
                {
                    return;
                }

                if ((int)response.StatusCode == 405)
                {
                    await ValidateBasicAsync(uri, username, password);
                    return;
                }

                if ((int)response.StatusCode == 401 || (int)response.StatusCode == 403)
                {
                    throw new UnauthorizedAccessException("Wrong username or password.");
                }

                throw new InvalidOperationException("Dimensions server returned HTTP " + (int)response.StatusCode + " while checking login.");
            }
        }

        private static async Task ValidateBasicAsync(Uri uri, string username, string password)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                var token = Convert.ToBase64String(Encoding.UTF8.GetBytes(username + ":" + password));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", token);
                using (var response = await Http.SendAsync(request))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        return;
                    }

                    if ((int)response.StatusCode == 401 || (int)response.StatusCode == 403)
                    {
                        throw new UnauthorizedAccessException("Wrong username or password.");
                    }

                    throw new InvalidOperationException("Dimensions server returned HTTP " + (int)response.StatusCode + " while checking login.");
                }
            }
        }
    }
    internal sealed class BranchManagerForm : Form
    {
        private const string SharedBranch = "shared-branch";
        private static readonly HashSet<string> ProtectedBranches = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "main", "master", "shared", "shared-branch"
        };

        private readonly ListBox _branchesList = new ListBox();
        private readonly Button _refreshButton = new Button();
        private readonly Button _deleteButton = new Button();
        private readonly Label _repoLabel = new Label();
        private readonly Label _statusLabel = new Label();
        private readonly ProgressBar _progressBar = new ProgressBar();
        private readonly RepoConfig _config;
        private readonly string _username;

        public BranchManagerForm(RepoConfig config, string username)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;
            _username = username ?? string.Empty;
            Text = "Mercury Survey Branch Manager";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 470);
            MinimumSize = new Size(680, 430);
            Font = new Font("Segoe UI", 9F);

            var title = new Label
            {
                Text = "Mercury Survey Branch Manager",
                Font = new Font(Font.FontFamily, 16F, FontStyle.Bold),
                Location = new Point(22, 20),
                Size = new Size(520, 36)
            };

            _repoLabel.Location = new Point(24, 70);
            _repoLabel.Size = new Size(660, 24);

            var listLabel = new Label
            {
                Text = "Repository Branches",
                Location = new Point(24, 110),
                Size = new Size(160, 24)
            };

            _branchesList.Location = new Point(24, 136);
            _branchesList.Size = new Size(430, 250);
            _branchesList.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
            _branchesList.SelectedIndexChanged += (sender, args) => UpdateDeleteButton();

            _refreshButton.Text = "Refresh";
            _refreshButton.Location = new Point(480, 136);
            _refreshButton.Size = new Size(170, 34);
            _refreshButton.Click += async (sender, args) => await RefreshBranchesAsync();

            _deleteButton.Text = "Delete Selected Branch";
            _deleteButton.Location = new Point(480, 184);
            _deleteButton.Size = new Size(170, 34);
            _deleteButton.Click += async (sender, args) => await DeleteSelectedBranchAsync();

            _progressBar.Location = new Point(24, 404);
            _progressBar.Size = new Size(660, 18);
            _progressBar.Style = ProgressBarStyle.Marquee;
            _progressBar.Visible = false;

            _statusLabel.Location = new Point(24, 428);
            _statusLabel.Size = new Size(660, 28);
            _statusLabel.ForeColor = Color.DimGray;

            Controls.AddRange(new Control[] { title, _repoLabel, listLabel, _branchesList, _refreshButton, _deleteButton, _progressBar, _statusLabel });

            _repoLabel.Text = "Repository: " + _config.RepositoryUrl + "    Logged in: " + _username;
            Shown += async (sender, args) => await RefreshBranchesAsync();
        }

        private async Task RefreshBranchesAsync()
        {
            if (_config == null)
            {
                return;
            }

            SetBusy(true, "Loading branches from GitHub...");
            try
            {
                var branches = await GithubClient.ListBranchesAsync(_config.RepositoryUrl, _config.Token);
                _branchesList.Items.Clear();
                foreach (var branch in branches.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                {
                    _branchesList.Items.Add(branch);
                }

                SetStatus("Loaded " + branches.Count.ToString() + " branch(es). Protected branches cannot be deleted.", false);
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message, true);
                MessageBox.Show(this, ex.Message, "Branch List Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                SetBusy(false, null);
                UpdateDeleteButton();
            }
        }

        private async Task DeleteSelectedBranchAsync()
        {
            var branch = Convert.ToString(_branchesList.SelectedItem ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(branch))
            {
                MessageBox.Show(this, "Select a branch to delete.", "Branch Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (ProtectedBranches.Contains(branch))
            {
                MessageBox.Show(this, "This branch is protected by the utility and cannot be deleted: " + branch, "Protected Branch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var message = "Delete GitHub branch '" + branch + "'?" + Environment.NewLine + Environment.NewLine +
                "This removes the template branch from the master repository. It does not delete local project folders.";
            if (MessageBox.Show(this, message, "Delete Branch", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            SetBusy(true, "Deleting branch " + branch + "...");
            try
            {
                await GithubClient.DeleteBranchAsync(_config.RepositoryUrl, branch, _config.Token);
                await RemoveTemplateMetadataAsync(branch);
                CleanLocalAppRepositoryFiles(branch);
                await RefreshBranchesAsync();
                SetStatus("Deleted branch '" + branch + "' and removed matching shared/local template metadata.", false);
                MessageBox.Show(this, "Branch deleted successfully." + Environment.NewLine + Environment.NewLine + branch, "Branch Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message, true);
                MessageBox.Show(this, ex.Message, "Delete Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                SetBusy(false, null);
                UpdateDeleteButton();
            }
        }

        private async Task RemoveTemplateMetadataAsync(string branch)
        {
            var shared = await GithubClient.DownloadTextFileAsync(_config.RepositoryUrl, SharedBranch, "repositories.json", _config.Token);
            if (string.IsNullOrWhiteSpace(shared))
            {
                return;
            }

            var updated = SharedConfigEditor.RemoveTemplateOrDeletedMarker(shared, _config.MappingKey, branch);
            if (string.Equals(shared.Trim(), updated.Trim(), StringComparison.Ordinal))
            {
                return;
            }

            await GithubClient.UploadTextFileAsync(_config.RepositoryUrl, SharedBranch, "repositories.json", updated, "Remove deleted template branch metadata", _config.Token);
        }

        private void CleanLocalAppRepositoryFiles(string branch)
        {
            foreach (var path in GetLocalRepositoryConfigPaths())
            {
                try
                {
                    if (!File.Exists(path))
                    {
                        continue;
                    }

                    var json = File.ReadAllText(path, Encoding.UTF8);
                    var updated = SharedConfigEditor.RemoveTemplateOrDeletedMarker(json, _config.MappingKey, branch);
                    if (!string.Equals(json.Trim(), updated.Trim(), StringComparison.Ordinal))
                    {
                        File.WriteAllText(path, updated, Encoding.UTF8);
                    }
                }
                catch
                {
                }
            }
        }

        private static IEnumerable<string> GetLocalRepositoryConfigPaths()
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var paths = new[]
            {
                Path.Combine(baseDirectory, "repositories.json"),
                Path.Combine(localAppData, "Programs", "Mercury Survey Programming V2", "repositories.json"),
                Path.Combine(localAppData, "Programs", "Mercury Survey Programming", "repositories.json"),
                Path.Combine(localAppData, "Mercury Survey Programming V2", "repositories.json"),
                Path.Combine(localAppData, "Mercury Survey Programming", "repositories.json"),
                Path.Combine(localAppData, "DownloadRepoShell", "repositories.json")
            };

            return paths.Where(path => !string.IsNullOrWhiteSpace(path)).Distinct(StringComparer.OrdinalIgnoreCase);
        }
        private void UpdateDeleteButton()
        {
            var branch = Convert.ToString(_branchesList.SelectedItem ?? string.Empty).Trim();
            _deleteButton.Enabled = !string.IsNullOrWhiteSpace(branch) && !ProtectedBranches.Contains(branch) && !_progressBar.Visible;
        }

        private void SetBusy(bool busy, string status)
        {
            _progressBar.Visible = busy;
            _refreshButton.Enabled = !busy;
            _branchesList.Enabled = !busy;
            if (!string.IsNullOrWhiteSpace(status))
            {
                SetStatus(status, false);
            }
        }

        private void SetStatus(string text, bool isError)
        {
            _statusLabel.ForeColor = isError ? Color.Firebrick : Color.DimGray;
            _statusLabel.Text = text ?? string.Empty;
        }
    }

    internal sealed class RepoConfig
    {
        public string MappingKey { get; set; }
        public string DimensionsUrl { get; set; }
        public string RepositoryUrl { get; set; }
        public string Token { get; set; }

        public static RepoConfig Load()
        {
            var json = LoadConfigJson();
            var serializer = new JavaScriptSerializer();
            var root = serializer.Deserialize<Dictionary<string, object>>(json);
            if (root == null || root.Count == 0)
            {
                throw new InvalidOperationException("Could not find repository mappings in repositories.json.");
            }

            foreach (var entry in root)
            {
                if (!entry.Key.StartsWith("dimensions", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var mapping = entry.Value as Dictionary<string, object>;
                if (mapping == null)
                {
                    continue;
                }

                var repositoryUrl = GetString(mapping, "repositoryUrl");
                if (string.IsNullOrWhiteSpace(repositoryUrl))
                {
                    repositoryUrl = GetString(mapping, "masterRepositoryUrl");
                }

                var token = GetString(mapping, "githubToken");
                if (string.IsNullOrWhiteSpace(token))
                {
                    token = GetString(mapping, "token");
                }
                if (string.IsNullOrWhiteSpace(token))
                {
                    token = GetString(mapping, "accessToken");
                }

                if (string.IsNullOrWhiteSpace(repositoryUrl))
                {
                    throw new InvalidOperationException("repositories.json does not contain repositoryUrl.");
                }

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("repositories.json does not contain a usable githubToken.");
                }

                return new RepoConfig
                {
                    MappingKey = entry.Key.Trim(),
                    DimensionsUrl = BuildDimensionsUrl(entry.Key),
                    RepositoryUrl = repositoryUrl.Trim(),
                    Token = token.Trim()
                };
            }

            throw new InvalidOperationException("Could not find a Dimensions repository mapping in repositories.json.");
        }

        private static string BuildDimensionsUrl(string mappingKey)
        {
            var cleaned = (mappingKey ?? string.Empty).Trim();
            if (cleaned.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || cleaned.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return cleaned.TrimEnd('/') + "/SPSSMR/DimensionNet/";
            }

            return "http://" + cleaned.Trim('/') + "/SPSSMR/DimensionNet/";
        }

        private static string LoadConfigJson()
        {
            var localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "repositories.json");
            if (File.Exists(localPath))
            {
                return File.ReadAllText(localPath, Encoding.UTF8);
            }

            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("repositories.json"))
            {
                if (stream == null)
                {
                    throw new FileNotFoundException("Could not find bundled repositories.json.");
                }

                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        private static string GetString(Dictionary<string, object> values, string key)
        {
            object value;
            if (!values.TryGetValue(key, out value) || value == null)
            {
                return null;
            }

            return Convert.ToString(value);
        }
    }

    internal static class SharedConfigEditor
    {
        private static readonly HashSet<string> MetadataKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "repositoryUrl", "masterRepositoryUrl", "repoUrl", "url", "githubToken", "githubTokenEncrypted", "token", "accessToken", "deletedTemplates"
        };

        public static string RemoveTemplateOrDeletedMarker(string json, string mappingKey, string templateKey)
        {
            if (string.IsNullOrWhiteSpace(json) || string.IsNullOrWhiteSpace(mappingKey) || string.IsNullOrWhiteSpace(templateKey))
            {
                return json;
            }

            var serializer = new JavaScriptSerializer();
            var root = serializer.Deserialize<Dictionary<string, object>>(json);
            if (root == null || !root.ContainsKey(mappingKey))
            {
                return json;
            }

            var mapping = root[mappingKey] as Dictionary<string, object>;
            if (mapping == null)
            {
                return json;
            }

            var normalized = NormalizeTemplateKey(templateKey);
            var keysToRemove = mapping.Keys.Where(key => string.Equals(NormalizeTemplateKey(key), normalized, StringComparison.OrdinalIgnoreCase) && !MetadataKeys.Contains(key)).ToList();
            foreach (var key in keysToRemove)
            {
                mapping.Remove(key);
            }

            object deletedObject;
            if (mapping.TryGetValue("deletedTemplates", out deletedObject))
            {
                var deletedValues = new List<string>();
                var deletedArray = deletedObject as object[];
                if (deletedArray != null)
                {
                    deletedValues.AddRange(deletedArray.Select(Convert.ToString));
                }
                else
                {
                    var deletedEnumerable = deletedObject as IEnumerable<object>;
                    if (deletedEnumerable != null)
                    {
                        deletedValues.AddRange(deletedEnumerable.Select(Convert.ToString));
                    }
                }

                deletedValues = deletedValues
                    .Where(value => !string.IsNullOrWhiteSpace(value) && !string.Equals(NormalizeTemplateKey(value), normalized, StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (deletedValues.Count == 0)
                {
                    mapping.Remove("deletedTemplates");
                }
                else
                {
                    mapping["deletedTemplates"] = deletedValues;
                }
            }

            return PrettyPrint(root, 0);
        }

        private static string NormalizeTemplateKey(string value)
        {
            var cleaned = (value ?? string.Empty).Trim().ToLowerInvariant();
            cleaned = Regex.Replace(cleaned, "[^a-z0-9_-]+", "_");
            cleaned = Regex.Replace(cleaned, "_+", "_").Trim('_', '-');
            return cleaned;
        }

        private static string PrettyPrint(object value, int indent)
        {
            var dictionary = value as Dictionary<string, object>;
            if (dictionary != null)
            {
                var lines = new List<string> { "{" };
                var entries = dictionary.ToList();
                for (var i = 0; i < entries.Count; i++)
                {
                    var suffix = i == entries.Count - 1 ? string.Empty : ",";
                    lines.Add(new string(' ', indent + 2) + "\"" + EscapeJsonString(entries[i].Key) + "\": " + PrettyPrint(entries[i].Value, indent + 2) + suffix);
                }
                lines.Add(new string(' ', indent) + "}");
                return string.Join(Environment.NewLine, lines.ToArray());
            }

            var list = value as IEnumerable<object>;
            if (list != null && !(value is string))
            {
                var items = list.ToList();
                if (items.Count == 0)
                {
                    return "[]";
                }

                var lines = new List<string> { "[" };
                for (var i = 0; i < items.Count; i++)
                {
                    var suffix = i == items.Count - 1 ? string.Empty : ",";
                    lines.Add(new string(' ', indent + 2) + PrettyPrint(items[i], indent + 2) + suffix);
                }
                lines.Add(new string(' ', indent) + "]");
                return string.Join(Environment.NewLine, lines.ToArray());
            }

            if (value is bool)
            {
                return (bool)value ? "true" : "false";
            }

            if (value == null)
            {
                return "null";
            }

            return "\"" + EscapeJsonString(Convert.ToString(value)) + "\"";
        }

        private static string EscapeJsonString(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
        }
    }
    internal static class GithubClient
    {
        private static readonly HttpClient Http = new HttpClient();

        public static async Task<List<string>> ListBranchesAsync(string repoUrl, string token)
        {
            var repo = ParseRepo(repoUrl);
            var branches = new List<string>();
            var page = 1;
            while (true)
            {
                var url = "https://api.github.com/repos/" + Uri.EscapeDataString(repo.Owner) + "/" + Uri.EscapeDataString(repo.Name) + "/branches?per_page=100&page=" + page.ToString();
                using (var request = CreateRequest(HttpMethod.Get, url, token))
                using (var response = await Http.SendAsync(request))
                {
                    var responseText = await response.Content.ReadAsStringAsync();
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new InvalidOperationException("GitHub could not list branches. HTTP " + (int)response.StatusCode + ": " + responseText);
                    }

                    var pageBranches = Regex.Matches(responseText, "\"name\"\\s*:\\s*\"(?<name>(?:\\\\.|[^\"])*)\"", RegexOptions.Singleline)
                        .Cast<Match>()
                        .Select(m => UnescapeJsonString(m.Groups["name"].Value).Trim())
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    if (pageBranches.Count == 0)
                    {
                        break;
                    }

                    branches.AddRange(pageBranches);
                    page++;
                }
            }

            return branches.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static async Task DeleteBranchAsync(string repoUrl, string branch, string token)
        {
            var repo = ParseRepo(repoUrl);
            var url = "https://api.github.com/repos/" + Uri.EscapeDataString(repo.Owner) + "/" + Uri.EscapeDataString(repo.Name) + "/git/refs/heads/" + EscapePath(branch);
            using (var request = CreateRequest(HttpMethod.Delete, url, token))
            using (var response = await Http.SendAsync(request))
            {
                var responseText = await response.Content.ReadAsStringAsync();
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return;
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException("GitHub could not delete branch '" + branch + "'. HTTP " + (int)response.StatusCode + ": " + responseText);
                }
            }
        }

        public static async Task<string> DownloadTextFileAsync(string repoUrl, string branch, string relativePath, string token)
        {
            var repo = ParseRepo(repoUrl);
            var url = ContentsUrl(repo, relativePath) + "?ref=" + Uri.EscapeDataString(branch);
            using (var request = CreateRequest(HttpMethod.Get, url, token))
            using (var response = await Http.SendAsync(request))
            {
                var responseText = await response.Content.ReadAsStringAsync();
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException("GitHub could not read " + relativePath + ". HTTP " + (int)response.StatusCode + ": " + responseText);
                }

                var content = GetJsonString(responseText, "content");
                if (string.IsNullOrWhiteSpace(content))
                {
                    return null;
                }

                return Encoding.UTF8.GetString(Convert.FromBase64String(Regex.Replace(content, "\\s", string.Empty)));
            }
        }

        public static async Task UploadTextFileAsync(string repoUrl, string branch, string relativePath, string text, string message, string token)
        {
            var repo = ParseRepo(repoUrl);
            var sha = await GetFileShaAsync(repo, branch, relativePath, token);
            var body = "{\"message\":\"" + EscapeJsonString(message) + "\",\"content\":\"" + Convert.ToBase64String(Encoding.UTF8.GetBytes(text ?? string.Empty)) + "\",\"branch\":\"" + EscapeJsonString(branch) + "\"" + (string.IsNullOrWhiteSpace(sha) ? string.Empty : ",\"sha\":\"" + EscapeJsonString(sha) + "\"") + "}";
            using (var request = CreateRequest(HttpMethod.Put, ContentsUrl(repo, relativePath), token))
            {
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                using (var response = await Http.SendAsync(request))
                {
                    var responseText = await response.Content.ReadAsStringAsync();
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new InvalidOperationException("GitHub could not update " + relativePath + ". HTTP " + (int)response.StatusCode + ": " + responseText);
                    }
                }
            }
        }

        private static async Task<string> GetFileShaAsync(Repo repo, string branch, string relativePath, string token)
        {
            var url = ContentsUrl(repo, relativePath) + "?ref=" + Uri.EscapeDataString(branch);
            using (var request = CreateRequest(HttpMethod.Get, url, token))
            using (var response = await Http.SendAsync(request))
            {
                var responseText = await response.Content.ReadAsStringAsync();
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException("GitHub could not read current " + relativePath + " SHA. HTTP " + (int)response.StatusCode + ": " + responseText);
                }

                return GetJsonString(responseText, "sha");
            }
        }

        private static HttpRequestMessage CreateRequest(HttpMethod method, string url, string token)
        {
            var request = new HttpRequestMessage(method, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            request.Headers.UserAgent.ParseAdd("MercurySurveyBranchManager/1.0");
            request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
            return request;
        }

        private static string ContentsUrl(Repo repo, string relativePath)
        {
            return "https://api.github.com/repos/" + Uri.EscapeDataString(repo.Owner) + "/" + Uri.EscapeDataString(repo.Name) + "/contents/" + EscapePath(relativePath);
        }

        private static Repo ParseRepo(string repoUrl)
        {
            var match = Regex.Match(repoUrl ?? string.Empty, "^https?://github\\.com/(?<owner>[^/\\s]+)/(?<repo>[^/\\s#?]+)", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                match = Regex.Match(repoUrl ?? string.Empty, "^git@github\\.com:(?<owner>[^/\\s]+)/(?<repo>[^/\\s#?]+)", RegexOptions.IgnoreCase);
            }

            if (!match.Success)
            {
                throw new InvalidOperationException("Repository URL must be a GitHub URL.");
            }

            var name = match.Groups["repo"].Value;
            if (name.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - 4);
            }

            return new Repo { Owner = match.Groups["owner"].Value, Name = name };
        }

        private static string EscapePath(string path)
        {
            return string.Join("/", (path ?? string.Empty).Split('/').Select(Uri.EscapeDataString));
        }

        private static string GetJsonString(string json, string propertyName)
        {
            var match = Regex.Match(json ?? string.Empty, "\"" + Regex.Escape(propertyName) + "\"\\s*:\\s*\"(?<value>(?:\\\\.|[^\"])*)\"", RegexOptions.Singleline);
            return match.Success ? UnescapeJsonString(match.Groups["value"].Value) : null;
        }

        private static string EscapeJsonString(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
        }

        private static string UnescapeJsonString(string value)
        {
            return (value ?? string.Empty).Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private sealed class Repo
        {
            public string Owner { get; set; }
            public string Name { get; set; }
        }
    }
}






