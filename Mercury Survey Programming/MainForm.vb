Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

Public Class MainForm
    Inherits Form

    Private Const NewProjectTextToReplace As String = ""

    Private ReadOnly _settings As AppSettings
    Private _authorizedUsername As String
    Private _authorizedDimensionsUrl As String

    Private ReadOnly _menuStrip As New MenuStrip()
    Private ReadOnly _helpMenuItem As New ToolStripMenuItem("Help")
    Private ReadOnly _helpUpdateChannelMenuItem As New ToolStripMenuItem("Update Channel...")
    Private ReadOnly _helpHealthCheckMenuItem As New ToolStripMenuItem("Diagnostics / Health Check...")
    Private ReadOnly _helpSyncLogMenuItem As New ToolStripMenuItem("View Sync Log...")
    Private ReadOnly _helpTemplateStatusMenuItem As New ToolStripMenuItem("Template Status...")
    Private ReadOnly _helpRepairMenuItem As New ToolStripMenuItem("Repair Local Setup...")
    Private ReadOnly _helpBackupMenuItem As New ToolStripMenuItem("Backup Local Config...")
    Private ReadOnly _helpOptionsMenuItem As New ToolStripMenuItem("Options...")
    Private ReadOnly _helpCheckUpdatesMenuItem As New ToolStripMenuItem("Check for Updates...")
    Private ReadOnly _helpVersionMenuItem As New ToolStripMenuItem("Version")
    Private ReadOnly _tabControl As New TabControl()
    Private ReadOnly _projectTabPage As New TabPage("Project")
    Private ReadOnly _superUserTabPage As New TabPage("Super User")
    Private ReadOnly _newProjectRadioButton As New RadioButton()
    Private ReadOnly _copyProjectRadioButton As New RadioButton()
    Private ReadOnly _demoProjectCheckBox As New CheckBox()
    Private ReadOnly _templateGroupBox As New GroupBox()
    Private ReadOnly _templateRadioButtons As New List(Of RadioButton)()
    Private ReadOnly _existingProjectLabel As New Label()
    Private ReadOnly _existingProjectTextBox As New TextBox()
    Private ReadOnly _browseExistingProjectButton As New Button()
    Private ReadOnly _repoUrlLabel As New Label()
    Private ReadOnly _repoUrlTextBox As New TextBox()
    Private ReadOnly _branchLabel As New Label()
    Private ReadOnly _projectNameTextBox As New TextBox()
    Private ReadOnly _branchTextBox As New TextBox()
    Private ReadOnly _saveLocationLabel As New Label()
    Private ReadOnly _saveLocationTextBox As New TextBox()
    Private ReadOnly _overwriteCheckBox As New CheckBox()
    Private ReadOnly _runButton As New Button()
    Private ReadOnly _exitButton As New Button()
    Private ReadOnly _currentOperationCaptionLabel As New Label()
    Private ReadOnly _statusLabel As New Label()
    Private ReadOnly _progressBar As New ProgressBar()
    Private ReadOnly _manageSuperUsersLinkLabel As New LinkLabel()
    Private ReadOnly _githubTokensButton As New Button()
    Private ReadOnly _superTemplateComboBox As New ComboBox()
    Private ReadOnly _superFolderTextBox As New TextBox()
    Private ReadOnly _superBrowseButton As New Button()
    Private ReadOnly _superCommentTextBox As New TextBox()
    Private ReadOnly _superResyncStructureCheckBox As New CheckBox()
    Private ReadOnly _superUploadButton As New Button()
    Private ReadOnly _superCurrentOperationCaptionLabel As New Label()
    Private ReadOnly _superProgressBar As New ProgressBar()
    Private ReadOnly _superStatusLabel As New Label()
    Private ReadOnly _busyTimer As New Timer()
    Private _isWorking As Boolean
    Private _busyBaseStatus As String = String.Empty
    Private _busyStep As Integer
    Private _hasShownMissingMasterTokenWarning As Boolean
    Private _hasSyncedTemplatesAfterOpen As Boolean
    Private _lastSuperTemplateKey As String = String.Empty

    Public Sub New(settings As AppSettings, authorizedUsername As String)
        _settings = settings
        _authorizedUsername = If(authorizedUsername, String.Empty).Trim()
        _authorizedDimensionsUrl = settings.DimensionsUrl
        BuildLayout()
        AddHandler Shown, AddressOf MainForm_Shown
        _saveLocationTextBox.Text = _settings.SaveLocation
        ApplySuperUserAccess()
        UpdateModeUi()
        ToggleInputs(False)
        _statusLabel.ForeColor = Color.DimGray
        _statusLabel.Text = "Syncing templates from GitHub..."
        _currentOperationCaptionLabel.Text = "Current operation: Syncing templates from GitHub"
    End Sub

    Private Sub BuildLayout()
        Text = "Mercury Survey Programming V2"
        AppBrand.ApplyTo(Me)
        StartPosition = FormStartPosition.CenterScreen
        MinimumSize = New Size(680, 500)
        ClientSize = New Size(680, 500)

        _menuStrip.Dock = DockStyle.Top
        _helpMenuItem.DropDownItems.AddRange({
            _helpUpdateChannelMenuItem,
            New ToolStripSeparator(),
            _helpOptionsMenuItem,
            _helpCheckUpdatesMenuItem,
            _helpVersionMenuItem,
            New ToolStripSeparator(),
            _helpHealthCheckMenuItem,
            _helpSyncLogMenuItem,
            _helpTemplateStatusMenuItem,
            _helpRepairMenuItem,
            _helpBackupMenuItem
        })
        _menuStrip.Items.Add(_helpMenuItem)
        MainMenuStrip = _menuStrip
        AddHandler _helpUpdateChannelMenuItem.Click, AddressOf UpdateChannelMenuItem_Click
        AddHandler _helpOptionsMenuItem.Click, AddressOf OptionsButton_Click
        AddHandler _helpCheckUpdatesMenuItem.Click, AddressOf CheckUpdatesButton_Click
        AddHandler _helpVersionMenuItem.Click, AddressOf VersionButton_Click
        AddHandler _helpHealthCheckMenuItem.Click, AddressOf HealthCheckMenuItem_Click
        AddHandler _helpSyncLogMenuItem.Click, AddressOf SyncLogMenuItem_Click
        AddHandler _helpTemplateStatusMenuItem.Click, AddressOf TemplateStatusMenuItem_Click
        AddHandler _helpRepairMenuItem.Click, AddressOf RepairMenuItem_Click
        AddHandler _helpBackupMenuItem.Click, AddressOf BackupMenuItem_Click

        _tabControl.Dock = DockStyle.Fill
        _tabControl.TabPages.Add(_projectTabPage)
        _tabControl.TabPages.Add(_superUserTabPage)
        AddHandler _tabControl.SelectedIndexChanged, AddressOf TabControl_SelectedIndexChanged

        Dim titleLabel = New Label() With {
            .Text = "Mercury Survey Programming V2",
            .Font = New Font(Font.FontFamily, 14.0F, FontStyle.Bold),
            .AutoSize = True,
            .Location = New Point(24, 20)
        }

        Dim actionGroupBox = New GroupBox() With {
            .Text = "Project Type",
            .Location = New Point(24, 58),
            .Size = New Size(610, 64)
        }

        _newProjectRadioButton.Text = "New Project"
        _newProjectRadioButton.Location = New Point(18, 27)
        _newProjectRadioButton.Size = New Size(120, 24)
        AddHandler _newProjectRadioButton.CheckedChanged, AddressOf ProjectTypeChanged

        _copyProjectRadioButton.Text = "Copy Project"
        _copyProjectRadioButton.Location = New Point(156, 27)
        _copyProjectRadioButton.Size = New Size(120, 24)
        AddHandler _copyProjectRadioButton.CheckedChanged, AddressOf ProjectTypeChanged

        actionGroupBox.Controls.AddRange({_newProjectRadioButton, _copyProjectRadioButton})

        AddLabel("Project Name", 24, 148)
        _projectNameTextBox.Location = New Point(158, 144)
        _projectNameTextBox.Size = New Size(300, 24)
        AddHandler _projectNameTextBox.KeyDown, AddressOf ProjectNameTextBox_KeyDown

        _demoProjectCheckBox.Text = "This is a demo project"
        _demoProjectCheckBox.Location = New Point(472, 144)
        _demoProjectCheckBox.Size = New Size(162, 24)

        _templateGroupBox.Text = "Template"
        _templateGroupBox.Location = New Point(24, 180)
        _templateGroupBox.Size = New Size(610, 64)

        _existingProjectLabel.Text = "Existing Project"
        _existingProjectLabel.Location = New Point(24, 188)
        _existingProjectLabel.Size = New Size(124, 24)
        _existingProjectTextBox.Location = New Point(158, 184)
        _existingProjectTextBox.Size = New Size(376, 24)
        _browseExistingProjectButton.Text = "Browse..."
        _browseExistingProjectButton.Location = New Point(544, 182)
        _browseExistingProjectButton.Size = New Size(90, 30)
        AddHandler _browseExistingProjectButton.Click, AddressOf BrowseExistingProjectButton_Click

        _repoUrlLabel.Text = "Repository URL"
        _repoUrlLabel.Location = New Point(24, 228)
        _repoUrlLabel.Size = New Size(124, 24)
        _repoUrlTextBox.Location = New Point(158, 224)
        _repoUrlTextBox.Size = New Size(476, 24)

        _branchLabel.Text = "Branch"
        _branchLabel.Location = New Point(24, 268)
        _branchLabel.Size = New Size(124, 24)
        _branchTextBox.Location = New Point(158, 264)
        _branchTextBox.Size = New Size(300, 24)

        _saveLocationLabel.Text = "Save Location"
        _saveLocationLabel.Location = New Point(24, 308)
        _saveLocationLabel.Size = New Size(124, 24)
        _saveLocationTextBox.Location = New Point(158, 304)
        _saveLocationTextBox.Size = New Size(376, 24)
        _saveLocationTextBox.ReadOnly = True

        _exitButton.Text = "Exit"
        _exitButton.Location = New Point(422, 230)
        _exitButton.Size = New Size(86, 34)
        AddHandler _exitButton.Click, AddressOf ExitButton_Click

        _overwriteCheckBox.Text = "Overwrite existing project folder"
        _overwriteCheckBox.Location = New Point(158, 346)
        _overwriteCheckBox.Size = New Size(230, 24)

        _runButton.Text = "Create"
        _runButton.Location = New Point(516, 230)
        _runButton.Size = New Size(118, 34)
        AddHandler _runButton.Click, AddressOf RunButton_Click

        _currentOperationCaptionLabel.Text = "Current operation"
        _currentOperationCaptionLabel.Location = New Point(24, 300)
        _currentOperationCaptionLabel.Size = New Size(610, 18)
        _currentOperationCaptionLabel.ForeColor = Color.DimGray

        _progressBar.Location = New Point(24, 322)
        _progressBar.Size = New Size(610, 18)
        _progressBar.Style = ProgressBarStyle.Blocks

        _statusLabel.Location = New Point(24, 348)
        _statusLabel.Size = New Size(610, 32)
        _statusLabel.ForeColor = Color.DimGray

        _busyTimer.Interval = 350
        AddHandler _busyTimer.Tick, AddressOf BusyTimer_Tick

        _projectTabPage.Controls.AddRange({
            titleLabel,
            actionGroupBox,
            _projectNameTextBox,
            _demoProjectCheckBox,
            _templateGroupBox,
            _existingProjectLabel,
            _existingProjectTextBox,
            _browseExistingProjectButton,
            _exitButton,
            _runButton,
            _currentOperationCaptionLabel,
            _progressBar,
            _statusLabel
        })

        BuildSuperUserLayout()
        Controls.Add(_tabControl)
        Controls.Add(_menuStrip)
    End Sub

    Private Sub AddLabel(text As String, x As Integer, y As Integer)
        _projectTabPage.Controls.Add(New Label() With {.Text = text, .Location = New Point(x, y), .Size = New Size(124, 24)})
    End Sub

    Private Sub AddSuperLabel(text As String, x As Integer, y As Integer)
        _superUserTabPage.Controls.Add(New Label() With {.Text = text, .Location = New Point(x, y), .Size = New Size(126, 24)})
    End Sub

    Private Sub BuildSuperUserLayout()
        Dim titleLabel = New Label() With {
            .Text = "Super User",
            .Font = New Font(Font.FontFamily, 14.0F, FontStyle.Bold),
            .AutoSize = True,
            .Location = New Point(24, 20)
        }

        _manageSuperUsersLinkLabel.Text = "Manage Super Users"
        _manageSuperUsersLinkLabel.Location = New Point(24, 62)
        _manageSuperUsersLinkLabel.Size = New Size(160, 24)
        AddHandler _manageSuperUsersLinkLabel.LinkClicked, AddressOf ManageSuperUsersLinkLabel_LinkClicked

        _githubTokensButton.Text = "Manage Templates..."
        _githubTokensButton.Location = New Point(202, 58)
        _githubTokensButton.Size = New Size(146, 30)
        AddHandler _githubTokensButton.Click, AddressOf GithubTokensButton_Click

        AddSuperLabel("Template", 24, 106)
        _superTemplateComboBox.Location = New Point(158, 102)
        _superTemplateComboBox.Size = New Size(250, 24)
        _superTemplateComboBox.DropDownStyle = ComboBoxStyle.DropDownList
        AddHandler _superTemplateComboBox.SelectedIndexChanged, AddressOf SuperTemplateComboBox_SelectedIndexChanged

        AddSuperLabel("Local Folder", 24, 146)
        _superFolderTextBox.Location = New Point(158, 142)
        _superFolderTextBox.Size = New Size(376, 24)
        _superBrowseButton.Text = "Browse..."
        _superBrowseButton.Location = New Point(544, 140)
        _superBrowseButton.Size = New Size(90, 30)
        AddHandler _superBrowseButton.Click, AddressOf SuperBrowseButton_Click

        AddSuperLabel("Comments", 24, 186)
        _superCommentTextBox.Location = New Point(158, 182)
        _superCommentTextBox.Size = New Size(376, 50)
        _superCommentTextBox.Multiline = True
        _superCommentTextBox.ScrollBars = ScrollBars.Vertical

        _superResyncStructureCheckBox.Text = "Completely resync GitHub directory structure"
        _superResyncStructureCheckBox.Location = New Point(158, 238)
        _superResyncStructureCheckBox.Size = New Size(340, 24)

        _superUploadButton.Text = "Upload"
        _superUploadButton.Location = New Point(516, 244)
        _superUploadButton.Size = New Size(118, 34)
        AddHandler _superUploadButton.Click, AddressOf SuperUploadButton_Click

        _superCurrentOperationCaptionLabel.Text = "Current operation"
        _superCurrentOperationCaptionLabel.Location = New Point(24, 292)
        _superCurrentOperationCaptionLabel.Size = New Size(610, 18)
        _superCurrentOperationCaptionLabel.ForeColor = Color.DimGray

        _superProgressBar.Location = New Point(24, 314)
        _superProgressBar.Size = New Size(610, 18)
        _superProgressBar.Style = ProgressBarStyle.Blocks

        _superStatusLabel.Location = New Point(24, 340)
        _superStatusLabel.Size = New Size(610, 54)
        _superStatusLabel.ForeColor = Color.DimGray

        _superUserTabPage.Controls.AddRange({
            titleLabel,
            _manageSuperUsersLinkLabel,
            _githubTokensButton,
            _superTemplateComboBox,
            _superFolderTextBox,
            _superBrowseButton,
            _superCommentTextBox,
            _superResyncStructureCheckBox,
            _superUploadButton,
            _superCurrentOperationCaptionLabel,
            _superProgressBar,
            _superStatusLabel
        })
    End Sub

    Private Sub GithubTokensButton_Click(sender As Object, e As EventArgs)
        ShowMissingMasterTokenWarning(force:=False)

        Using templateForm = New TemplateManagerForm(_settings)
            templateForm.ShowDialog(Me)
        End Using

        RefreshSettingsDisplay()
    End Sub

    Private Sub TabControl_SelectedIndexChanged(sender As Object, e As EventArgs)
        If _tabControl.SelectedTab Is _superUserTabPage Then
            ShowMissingMasterTokenWarning(force:=False)
        End If
    End Sub

    Private Sub ShowMissingMasterTokenWarning(force As Boolean)
        If Not force AndAlso _hasShownMissingMasterTokenWarning Then
            Return
        End If

        If _settings.HasMasterRepositoryGithubTokenForDimensionsUrl(_settings.DimensionsUrl) Then
            Return
        End If

        _hasShownMissingMasterTokenWarning = True
        PromptForMissingMasterToken()
    End Sub

    Private Sub PromptForMissingMasterToken()
        Using promptForm = New Form()
            promptForm.Text = "Master Token Missing"
            AppBrand.ApplyTo(promptForm)
            promptForm.StartPosition = FormStartPosition.CenterParent
            promptForm.FormBorderStyle = FormBorderStyle.FixedDialog
            promptForm.MaximizeBox = False
            promptForm.MinimizeBox = False
            promptForm.ClientSize = New Size(560, 220)

            Dim messageLabel = New Label() With {
                .Text = "No master GitHub token is saved for this Dimensions URL." & Environment.NewLine &
                    "Paste the master repository token now so downloads, uploads, and shared sync can use it.",
                .Location = New Point(18, 16),
                .Size = New Size(520, 52)
            }

            Dim urlLabel = New Label() With {
                .Text = "Dimensions URL",
                .Location = New Point(18, 82),
                .Size = New Size(120, 24)
            }

            Dim urlTextBox = New TextBox() With {
                .Text = _settings.DimensionsUrl,
                .Location = New Point(142, 78),
                .Size = New Size(396, 24),
                .ReadOnly = True
            }

            Dim tokenLabel = New Label() With {
                .Text = "Master Token",
                .Location = New Point(18, 122),
                .Size = New Size(120, 24)
            }

            Dim tokenTextBox = New TextBox() With {
                .Location = New Point(142, 118),
                .Size = New Size(396, 24),
                .UseSystemPasswordChar = True
            }

            Dim saveButton = New Button() With {.Text = "Save", .Location = New Point(366, 170), .Size = New Size(82, 30)}
            Dim cancelButton = New Button() With {.Text = "Cancel", .Location = New Point(456, 170), .Size = New Size(82, 30)}

            AddHandler saveButton.Click, Sub()
                                             If String.IsNullOrWhiteSpace(tokenTextBox.Text) Then
                                                 MessageBox.Show(promptForm, "Paste the master GitHub token.", "Token Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                                 tokenTextBox.Focus()
                                                 Return
                                             End If

                                             Try
                                                 _settings.SetMasterRepositoryGithubTokenForDimensionsUrl(_settings.DimensionsUrl, tokenTextBox.Text)
                                                 _settings.Save()
                                                 tokenTextBox.Clear()
                                                 promptForm.DialogResult = DialogResult.OK
                                                 promptForm.Close()
                                             Catch ex As Exception
                                                 MessageBox.Show(promptForm, ex.Message, "Token Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                             End Try
                                         End Sub
            AddHandler cancelButton.Click, Sub()
                                               promptForm.DialogResult = DialogResult.Cancel
                                               promptForm.Close()
                                           End Sub

            promptForm.AcceptButton = saveButton
            promptForm.CancelButton = cancelButton
            promptForm.Controls.AddRange({messageLabel, urlLabel, urlTextBox, tokenLabel, tokenTextBox, saveButton, cancelButton})

            promptForm.ShowDialog(Me)
        End Using
    End Sub

    Private Sub RefreshSettingsDisplay()
        _saveLocationTextBox.Text = _settings.SaveLocation
        RefreshTemplateOptions()
        RefreshSuperTemplateOptions()
    End Sub

    Private Sub ProjectTypeChanged(sender As Object, e As EventArgs)
        UpdateModeUi()
    End Sub

    Private Sub UpdateModeUi()
        Dim isNewProject = _newProjectRadioButton.Checked
        Dim isCopyProject = _copyProjectRadioButton.Checked
        _existingProjectLabel.Visible = isCopyProject
        _existingProjectTextBox.Visible = isCopyProject
        _browseExistingProjectButton.Visible = isCopyProject
        _existingProjectTextBox.Enabled = isCopyProject
        _browseExistingProjectButton.Enabled = isCopyProject
        _templateGroupBox.Visible = isNewProject
        _templateGroupBox.Enabled = isNewProject

        _repoUrlLabel.Visible = False
        _repoUrlTextBox.Visible = False
        _repoUrlTextBox.Enabled = False
        _branchLabel.Visible = False
        _branchTextBox.Visible = False
        _branchTextBox.Enabled = False
        _saveLocationLabel.Visible = False
        _saveLocationTextBox.Visible = False
        _overwriteCheckBox.Visible = False
        _overwriteCheckBox.Checked = False

        If isCopyProject Then
            _runButton.Text = "Copy"
        Else
            _runButton.Text = "Create"
        End If

        If isNewProject Then
            _repoUrlTextBox.Text = _settings.GetRepositoryUrlForDimensionsUrl(_settings.DimensionsUrl, GetSelectedTemplateKey())
        Else
            _repoUrlTextBox.Text = String.Empty
        End If

        LayoutActionArea()
    End Sub

    Private Async Sub MainForm_Shown(sender As Object, e As EventArgs)
        If _hasSyncedTemplatesAfterOpen Then
            Return
        End If

        _hasSyncedTemplatesAfterOpen = True
        Await SyncTemplatesForProjectTabAsync()
    End Sub

    Private Async Function SyncTemplatesForProjectTabAsync() As Task
        ToggleInputs(False)
        StartWorkingAnimation("Syncing templates from GitHub")

        Try
            If Await _settings.SyncRepositoryMappingsFromGithubAsync() Then
                AppLogger.Info("Repository configuration synced from GitHub after main form opened.")
            End If

            Dim importedTemplates = Await _settings.MergeTemplateBranchesFromGithubAsync(_settings.DimensionsUrl)
            If importedTemplates > 0 Then
                AppLogger.Info("Template branch list imported for Project tab. Added: " & importedTemplates.ToString(Globalization.CultureInfo.InvariantCulture))
                Try
                    Await _settings.UploadRepositoryMappingsToGithubAsync(GetSelectedTemplateKey())
                    AppLogger.Info("Template metadata synced to GitHub after branch import.")
                Catch syncEx As Exception
                    AppLogger.Error("Could not sync imported template metadata to GitHub.", syncEx)
                End Try
            End If

            RefreshSettingsDisplay()
            ApplySuperUserAccess()

            StopWorkingAnimation()
            _progressBar.Value = 0
            If _settings.GetVisibleTemplateKeysForDimensionsUrl(_settings.DimensionsUrl).Count = 0 Then
                _statusLabel.ForeColor = Color.Firebrick
                _statusLabel.Text = "No visible templates were found for this Dimensions URL."
                _currentOperationCaptionLabel.Text = "Current operation: Template sync completed with no visible templates"
            Else
                _statusLabel.ForeColor = Color.DimGray
                _statusLabel.Text = String.Empty
                _currentOperationCaptionLabel.Text = "Current operation"
            End If
        Catch ex As Exception
            StopWorkingAnimation()
            _progressBar.Value = 0
            _statusLabel.ForeColor = Color.Firebrick
            _statusLabel.Text = "Could not sync templates from GitHub. Check the log for details."
            _currentOperationCaptionLabel.Text = "Current operation: Template sync failed"
            AppLogger.Error("Could not sync templates for Project tab after login.", ex)
        Finally
            ToggleInputs(True)
            UpdateModeUi()
        End Try
    End Function

    Private Async Sub RunButton_Click(sender As Object, e As EventArgs)
        Await RunProjectActionAsync()
    End Sub

    Private Async Sub ProjectNameTextBox_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode <> Keys.Enter Then
            Return
        End If

        e.SuppressKeyPress = True
        If _runButton.Enabled Then
            Await RunProjectActionAsync()
        End If
    End Sub

    Private Async Function RunProjectActionAsync() As Task
        If _settings.IsOptionsIncomplete() Then
            Using setupForm = New SetupForm(_settings, requireValues:=True)
                If setupForm.ShowDialog(Me) <> DialogResult.OK Then
                    Return
                End If
            End Using

            RefreshSettingsDisplay()
        End If

        If Not _newProjectRadioButton.Checked AndAlso Not _copyProjectRadioButton.Checked Then
            MessageBox.Show(Me, "Select New Project or Copy Project before continuing.", "Project Type Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AppLogger.Info("Project operation blocked because no project type was selected.")
            Return
        End If

        Dim isDemoProject = _demoProjectCheckBox.Checked
        Dim projectName = NormalizeProjectName(_projectNameTextBox.Text, isDemoProject)
        If String.IsNullOrWhiteSpace(projectName) Then
            MessageBox.Show(Me, "Enter a project name.", "Project Name Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            _projectNameTextBox.Focus()
            Return
        End If

        _projectNameTextBox.Text = projectName

        Dim selectedTemplateKey = GetSelectedTemplateKey()
        If _newProjectRadioButton.Checked AndAlso String.IsNullOrWhiteSpace(selectedTemplateKey) Then
            Dim visibleTemplateCount = _settings.GetVisibleTemplateKeysForDimensionsUrl(_settings.DimensionsUrl).Count
            If visibleTemplateCount = 0 Then
                MessageBox.Show(Me, "No visible templates are available for this Dimensions URL. Use Super User > Manage Templates to show a template.", "Template Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                AppLogger.Info("New Project blocked because no visible templates are configured for Dimensions URL: " & _settings.DimensionsUrl)
            Else
                MessageBox.Show(Me, "Select a template before creating the project.", "Template Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                AppLogger.Info("New Project blocked because no template was selected for Dimensions URL: " & _settings.DimensionsUrl)
            End If

            _templateGroupBox.Focus()
            Return
        End If

        Dim selectedTemplateName = _settings.GetTemplateDisplayNameForDimensionsUrl(_settings.DimensionsUrl, selectedTemplateKey)

        Dim repositoryUrl = If(_newProjectRadioButton.Checked, _settings.GetRepositoryUrlForDimensionsUrl(_settings.DimensionsUrl, selectedTemplateKey), Nothing)
        Dim oldMddName = If(_newProjectRadioButton.Checked, _settings.GetOldMddNameForDimensionsUrl(_settings.DimensionsUrl, selectedTemplateKey), Nothing)
        Dim repositoryBranch = If(_newProjectRadioButton.Checked, _settings.GetBranchForDimensionsUrl(_settings.DimensionsUrl, selectedTemplateKey), String.Empty)
        Dim githubToken = If(_newProjectRadioButton.Checked, _settings.GetGithubTokenForDimensionsUrl(_settings.DimensionsUrl, selectedTemplateKey), String.Empty)
        Dim projectSaveLocation As String

        Try
            projectSaveLocation = _settings.GetProjectSaveLocation()
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Save Location Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AppLogger.Error("Project operation blocked because save location could not be resolved.", ex)
            Return
        End Try

        If _copyProjectRadioButton.Checked AndAlso String.IsNullOrWhiteSpace(_existingProjectTextBox.Text) Then
            MessageBox.Show(Me, "Select the existing project folder to copy.", "Existing Project Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            _existingProjectTextBox.Focus()
            Return
        End If

        If _newProjectRadioButton.Checked AndAlso String.IsNullOrWhiteSpace(repositoryUrl) Then
            Dim message = "No GitHub repository is configured for this Dimensions URL and template: " & _settings.DimensionsUrl & " / " & selectedTemplateName & Environment.NewLine & Environment.NewLine &
                "Add a matching entry to:" & Environment.NewLine & AppSettings.GetRepositoryMappingsPath()
            MessageBox.Show(Me, message, "Repository Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AppLogger.Info("New Project blocked because no repository mapping exists for Dimensions URL/template: " & _settings.DimensionsUrl & " / " & selectedTemplateName)
            Return
        End If

        Dim allowExistingProjectNumber = False
        Try
            Dim conflictInfo = If(isDemoProject, Nothing, GithubRepositoryDownloader.GetProjectConflictInfo(projectSaveLocation, projectName))
            If conflictInfo IsNot Nothing Then
                Dim conflictMessage = "Project " & conflictInfo.ProjectNumber & " already exists." & Environment.NewLine & Environment.NewLine &
                    "Do you still want to create a new project?" & Environment.NewLine & Environment.NewLine &
                    "Existing loose content inside:" & Environment.NewLine &
                    conflictInfo.ExistingProjectNumberPath & Environment.NewLine & Environment.NewLine &
                    "will be moved to:" & Environment.NewLine &
                    conflictInfo.ArchivePath & Environment.NewLine & Environment.NewLine &
                    "The new project will be created as:" & Environment.NewLine &
                    conflictInfo.ProposedTargetPath

                If MessageBox.Show(Me, conflictMessage, "Project Already Exists", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
                    AppLogger.Info("Project operation cancelled because project number already exists: " & conflictInfo.ProjectNumber)
                    Return
                End If

                allowExistingProjectNumber = True
            End If
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "Project Folder Check Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            AppLogger.Error("Project operation blocked during duplicate project check.", ex)
            Return
        End Try

        ToggleInputs(False)
        AppLogger.Info("Project operation started. Mode: " & If(_copyProjectRadioButton.Checked, "Copy Project", "New Project") & "; Template: " & selectedTemplateName & "; Project name: " & projectName & "; Save location: " & projectSaveLocation)
        StartWorkingAnimation("Starting")

        Try
            Dim targetPath As String

            If _copyProjectRadioButton.Checked Then
                targetPath = Await GithubRepositoryDownloader.CopyExistingProjectAsync(
                    _existingProjectTextBox.Text.Trim(),
                    projectSaveLocation,
                    projectName,
                    overwrite:=False,
                    progress:=AddressOf SetStatus,
                    allowExistingProjectNumber:=allowExistingProjectNumber,
                    isDemoProject:=isDemoProject)
            Else
                SetStatus("Checking whether a template upload is in progress...")
                Await _settings.EnsureNoTemplateUploadInProgressAsync()

                targetPath = Await GithubRepositoryDownloader.DownloadAsync(
                    repositoryUrl,
                    projectSaveLocation,
                    projectName,
                    branch:=repositoryBranch,
                    githubToken:=githubToken,
                    overwrite:=False,
                    shouldRenameTextInstances:=True,
                    textToReplace:=If(String.IsNullOrWhiteSpace(oldMddName), NewProjectTextToReplace, oldMddName),
                    progress:=AddressOf SetStatus,
                    allowExistingProjectNumber:=allowExistingProjectNumber,
                    additionalTextToReplace:=New String() {selectedTemplateKey, repositoryBranch, selectedTemplateName},
                    isDemoProject:=isDemoProject)
            End If

            StopWorkingAnimation()
            _statusLabel.ForeColor = Color.ForestGreen
            _statusLabel.Text = "Completed: " & targetPath
            AppLogger.Info("Project operation completed. Target path: " & targetPath)
            Try
                Dim trackedProjectName = Path.GetFileName(targetPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                If String.IsNullOrWhiteSpace(trackedProjectName) Then
                    trackedProjectName = projectName
                End If

                WeeklyUpdateTracker.TrackCreatedProject(_settings.SaveLocation, trackedProjectName, DateTime.Now)
                AppLogger.Info("Weekly update tracked for " & If(_copyProjectRadioButton.Checked, "copied", "created") & " project: " & trackedProjectName)
            Catch weeklyEx As Exception
                AppLogger.Error("Project was created/copied, but weekly update tracking failed.", weeklyEx)
                MessageBox.Show(Me, "Project was created/copied, but weekly update tracking failed:" & Environment.NewLine & weeklyEx.Message, "Weekly Update Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try

            Dim projectReadyChoice = ShowProjectReadyDialog(targetPath)
            If projectReadyChoice.OpenProject Then
                OpenProjectFolder(targetPath)
            End If

            If projectReadyChoice.CloseApplication Then
                Close()
                Return
            End If

            ClearProjectTabFields()
        Catch ex As Exception
            StopWorkingAnimation()
            _statusLabel.ForeColor = Color.Firebrick
            _statusLabel.Text = ex.Message
            AppLogger.Error("Project operation failed.", ex)
            MessageBox.Show(Me, ex.Message, "Project Action Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Finally
            ToggleInputs(True)
            UpdateModeUi()
        End Try
    End Function

    Private Sub ClearProjectTabFields()
        _projectNameTextBox.Text = String.Empty
        _existingProjectTextBox.Text = String.Empty
        _copyProjectRadioButton.Checked = False
        _demoProjectCheckBox.Checked = False
        _progressBar.MarqueeAnimationSpeed = 0
        _progressBar.Style = ProgressBarStyle.Blocks
        _progressBar.Value = 0
        _currentOperationCaptionLabel.Text = "Current operation"
        _statusLabel.ForeColor = Color.DimGray
        _statusLabel.Text = String.Empty
        For Each radioButton In _templateRadioButtons
            radioButton.Checked = False
        Next
        UpdateModeUi()
        _projectNameTextBox.Focus()
    End Sub

    Private Sub OptionsButton_Click(sender As Object, e As EventArgs)
        Dim oldDimensionsUrl = _settings.DimensionsUrl
        AppLogger.Info("Opening setup/options from main form.")

        Using optionsForm = New OptionsForm(_settings, requireValues:=True, allowRemoveUrls:=_settings.IsSuperUser(_authorizedUsername))
            If optionsForm.ShowDialog(Me) <> DialogResult.OK Then
                Return
            End If
        End Using

        RefreshSettingsDisplay()

        If Not String.Equals(oldDimensionsUrl, _settings.DimensionsUrl, StringComparison.OrdinalIgnoreCase) OrElse
            Not String.Equals(_authorizedDimensionsUrl, _settings.DimensionsUrl, StringComparison.OrdinalIgnoreCase) Then
            Using loginForm = New LoginForm(_settings)
                If loginForm.ShowDialog(Me) = DialogResult.OK Then
                    _authorizedDimensionsUrl = _settings.DimensionsUrl
                    _authorizedUsername = loginForm.AuthorizedUsername
                    Try
                        _settings.SyncSuperUsersFromGithubAsync().GetAwaiter().GetResult()
                    Catch ex As Exception
                        AppLogger.Error("Could not sync superuser list from GitHub after re-login.", ex)
                    End Try
                    ApplySuperUserAccess()
                Else
                    Close()
                End If
            End Using
        End If
    End Sub

    Private Async Sub CheckUpdatesButton_Click(sender As Object, e As EventArgs)
        Dim updateStarted = False

        ToggleInputs(False)
        _currentOperationCaptionLabel.Text = "Current operation: Checking for updates"
        _statusLabel.ForeColor = Color.DimGray
        _statusLabel.Text = "Checking for updates..."
        _progressBar.Style = ProgressBarStyle.Marquee
        _progressBar.MarqueeAnimationSpeed = 35

        Try
            updateStarted = Await AppUpdater.CheckAndRunUpdateIfAvailableAsync(Me, notifyWhenCurrent:=True)
            If updateStarted Then
                AppLogger.Info("Application closing so the updater can install the new version.")
                Application.Exit()
                Return
            End If
        Finally
            If Not updateStarted AndAlso Not IsDisposed Then
                _progressBar.MarqueeAnimationSpeed = 0
                _progressBar.Style = ProgressBarStyle.Blocks
                _progressBar.Value = 0
                _statusLabel.ForeColor = Color.DimGray
                _statusLabel.Text = "Update check completed."
                ToggleInputs(True)
                UpdateModeUi()
            End If
        End Try
    End Sub

    Private Sub VersionButton_Click(sender As Object, e As EventArgs)
        Dim appAssembly = GetType(MainForm).Assembly
        Dim assemblyVersion = appAssembly.GetName().Version
        Dim exePath = appAssembly.Location
        Dim fileVersion = FileVersionInfo.GetVersionInfo(exePath).FileVersion
        Dim message = "Mercury Survey Programming V2" & Environment.NewLine & Environment.NewLine &
            "Current version: " & If(fileVersion, assemblyVersion.ToString()) & Environment.NewLine &
            "Assembly version: " & assemblyVersion.ToString() & Environment.NewLine &
            "Update channel: " & _settings.GetUpdateChannelDisplayName() & Environment.NewLine & Environment.NewLine &
            "Installed path:" & Environment.NewLine & exePath

        MessageBox.Show(Me, message, "Current Version", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub UpdateChannelMenuItem_Click(sender As Object, e As EventArgs)
        Dim useTest = String.Equals(AppSettings.NormalizeUpdateChannel(_settings.UpdateChannel), "test", StringComparison.OrdinalIgnoreCase)
        Dim result = MessageBox.Show(Me,
            "Current update channel: " & _settings.GetUpdateChannelDisplayName() & Environment.NewLine & Environment.NewLine &
            "Choose Yes for Test updates, or No for Stable updates.",
            "Update Channel",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question,
            If(useTest, MessageBoxDefaultButton.Button1, MessageBoxDefaultButton.Button2))

        If result = DialogResult.Cancel Then
            Return
        End If

        _settings.UpdateChannel = If(result = DialogResult.Yes, "test", "stable")
        _settings.Save()
        MessageBox.Show(Me, "Update channel set to " & _settings.GetUpdateChannelDisplayName() & ".", "Update Channel", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Async Sub HealthCheckMenuItem_Click(sender As Object, e As EventArgs)
        ToggleInputs(False)
        _statusLabel.Text = "Running diagnostics..."
        _progressBar.Style = ProgressBarStyle.Marquee
        _progressBar.MarqueeAnimationSpeed = 35

        Try
            Dim report = New System.Text.StringBuilder()
            report.AppendLine("Mercury Survey Programming V2 diagnostics")
            report.AppendLine("Generated: " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            report.AppendLine()
            report.AppendLine("Dimensions URL: " & If(_settings.DimensionsUrl, String.Empty))
            report.AppendLine("User: " & If(_authorizedUsername, String.Empty))
            report.AppendLine("Update channel: " & _settings.GetUpdateChannelDisplayName())
            report.AppendLine("Output root: " & If(_settings.SaveLocation, String.Empty))
            report.AppendLine("Output root exists: " & Directory.Exists(_settings.SaveLocation).ToString())
            report.AppendLine("Master repo: " & If(_settings.GetSharedConfigurationRepositoryUrl(), String.Empty))
            report.AppendLine("Shared branch: " & If(_settings.GetSharedConfigurationBranch(), String.Empty))
            report.AppendLine("Master token available: " & _settings.HasMasterRepositoryGithubTokenForDimensionsUrl(_settings.DimensionsUrl).ToString())
            report.AppendLine("Shared token available: " & (Not String.IsNullOrWhiteSpace(_settings.GetSharedConfigurationReadToken())).ToString())
            report.AppendLine("Template count: " & _settings.GetTemplateKeysForDimensionsUrl(_settings.DimensionsUrl).Count.ToString())
            report.AppendLine("Visible template count: " & _settings.GetVisibleTemplateKeysForDimensionsUrl(_settings.DimensionsUrl).Count.ToString())
            report.AppendLine()

            Try
                Await GithubRepositoryUploader.DownloadTextFileAsync(_settings.GetSharedConfigurationRepositoryUrl(), _settings.GetSharedConfigurationBranch(), _settings.GetSharedConfigurationReadToken(), "repositories.json")
                report.AppendLine("repositories.json: OK")
            Catch ex As Exception
                report.AppendLine("repositories.json: FAILED - " & ex.Message)
            End Try

            Try
                Await GithubRepositoryUploader.DownloadTextFileAsync(_settings.GetSharedConfigurationRepositoryUrl(), _settings.GetSharedConfigurationBranch(), _settings.GetSharedConfigurationReadToken(), "superusers.json")
                report.AppendLine("superusers.json: OK")
            Catch ex As Exception
                report.AppendLine("superusers.json: FAILED - " & ex.Message)
            End Try

            ShowTextDialog("Diagnostics / Health Check", report.ToString())
        Finally
            _progressBar.MarqueeAnimationSpeed = 0
            _progressBar.Style = ProgressBarStyle.Blocks
            _progressBar.Value = 0
            _statusLabel.Text = "Diagnostics completed."
            ToggleInputs(True)
            UpdateModeUi()
        End Try
    End Sub

    Private Sub SyncLogMenuItem_Click(sender As Object, e As EventArgs)
        Dim logPath = AppLogger.GetLogPath()
        If Not File.Exists(logPath) Then
            MessageBox.Show(Me, "No log file was found yet." & Environment.NewLine & logPath, "Sync Log", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim lines = File.ReadAllLines(logPath)
        Dim recentLines = lines.Skip(Math.Max(0, lines.Length - 250)).ToArray()
        ShowTextDialog("Sync Log", String.Join(Environment.NewLine, recentLines))
    End Sub

    Private Sub TemplateStatusMenuItem_Click(sender As Object, e As EventArgs)
        Dim report = New System.Text.StringBuilder()
        report.AppendLine("Template status for " & _settings.DimensionsUrl)
        report.AppendLine("Master repo: " & If(_settings.GetMasterRepositoryUrlForDimensionsUrl(_settings.DimensionsUrl), String.Empty))
        report.AppendLine()

        For Each templateKey As String In _settings.GetTemplateKeysForDimensionsUrl(_settings.DimensionsUrl)
            Dim info = _settings.GetTemplateInfoForDimensionsUrl(_settings.DimensionsUrl, templateKey)
            report.AppendLine(_settings.GetTemplateDisplayNameForDimensionsUrl(_settings.DimensionsUrl, templateKey))
            report.AppendLine("  Key: " & templateKey)
            report.AppendLine("  Branch: " & If(_settings.GetBranchForDimensionsUrl(_settings.DimensionsUrl, templateKey), String.Empty))
            report.AppendLine("  Old MDD: " & If(_settings.GetOldMddNameForDimensionsUrl(_settings.DimensionsUrl, templateKey), String.Empty))
            report.AppendLine("  Visible: " & If(info Is Nothing, True, info.Visible).ToString())
            report.AppendLine()
        Next

        If _settings.GetTemplateKeysForDimensionsUrl(_settings.DimensionsUrl).Count = 0 Then
            report.AppendLine("No templates are currently loaded for this Dimensions URL.")
        End If

        ShowTextDialog("Template Status", report.ToString())
    End Sub

    Private Async Sub RepairMenuItem_Click(sender As Object, e As EventArgs)
        If MessageBox.Show(Me, "Repair local setup by clearing transient template JSON and re-downloading shared configuration from GitHub?", "Repair Local Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If

        ToggleInputs(False)
        _statusLabel.Text = "Repairing local setup..."
        _progressBar.Style = ProgressBarStyle.Marquee
        _progressBar.MarqueeAnimationSpeed = 35

        Try
            AppSettings.DeleteTransientRepositoryJsonCaches()
            Await _settings.SyncRepositoryMappingsFromGithubAsync()
            Await _settings.MergeAllTemplateBranchesFromGithubAsync()
            Await _settings.SyncSuperUsersFromGithubAsync()
            RefreshSettingsDisplay()
            MessageBox.Show(Me, "Local setup repaired and shared configuration reloaded.", "Repair Local Setup", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show(Me, "Repair failed:" & Environment.NewLine & ex.Message, "Repair Local Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Finally
            _progressBar.MarqueeAnimationSpeed = 0
            _progressBar.Style = ProgressBarStyle.Blocks
            _progressBar.Value = 0
            _statusLabel.Text = "Repair completed."
            ToggleInputs(True)
            UpdateModeUi()
        End Try
    End Sub

    Private Sub BackupMenuItem_Click(sender As Object, e As EventArgs)
        Dim settingsPath = AppSettings.GetSettingsPath()
        If Not File.Exists(settingsPath) Then
            MessageBox.Show(Me, "No local configuration file was found to back up." & Environment.NewLine & settingsPath, "Backup Local Config", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Using dialog = New SaveFileDialog()
            dialog.Title = "Backup Local Configuration"
            dialog.Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*"
            dialog.FileName = "Mercury Survey Programming V2 configuration backup.json"
            If dialog.ShowDialog(Me) <> DialogResult.OK Then
                Return
            End If

            File.Copy(settingsPath, dialog.FileName, True)
            MessageBox.Show(Me, "Local configuration backup created." & Environment.NewLine & dialog.FileName, "Backup Local Config", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End Using
    End Sub

    Private Sub ShowTextDialog(title As String, text As String)
        Using dialog = New Form()
            dialog.Text = title
            AppBrand.ApplyTo(dialog)
            dialog.StartPosition = FormStartPosition.CenterParent
            dialog.MinimizeBox = False
            dialog.ClientSize = New Size(720, 500)

            Dim textBox = New TextBox() With {
                .Multiline = True,
                .ReadOnly = True,
                .ScrollBars = ScrollBars.Both,
                .WordWrap = False,
                .Location = New Point(12, 12),
                .Size = New Size(696, 430),
                .Text = If(text, String.Empty)
            }

            Dim closeButton = New Button() With {
                .Text = "Close",
                .Location = New Point(614, 454),
                .Size = New Size(94, 30)
            }
            AddHandler closeButton.Click, Sub()
                                             dialog.Close()
                                         End Sub

            dialog.Controls.AddRange({textBox, closeButton})
            dialog.AcceptButton = closeButton
            dialog.CancelButton = closeButton
            dialog.ShowDialog(Me)
        End Using
    End Sub
    Private Sub BrowseExistingProjectButton_Click(sender As Object, e As EventArgs)
        Using dialog = New FolderBrowserDialog()
            dialog.Description = "Select the existing project folder to copy"

            If Directory.Exists(_existingProjectTextBox.Text) Then
                dialog.SelectedPath = _existingProjectTextBox.Text
            ElseIf Directory.Exists(_settings.SaveLocation) Then
                dialog.SelectedPath = _settings.SaveLocation
            End If

            If dialog.ShowDialog(Me) = DialogResult.OK Then
                _existingProjectTextBox.Text = dialog.SelectedPath
            End If
        End Using
    End Sub

    Private Sub SuperBrowseButton_Click(sender As Object, e As EventArgs)
        Using dialog = New FolderBrowserDialog()
            dialog.Description = "Select the local folder to upload"

            If Directory.Exists(_superFolderTextBox.Text) Then
                dialog.SelectedPath = _superFolderTextBox.Text
            ElseIf Directory.Exists(_settings.SaveLocation) Then
                dialog.SelectedPath = _settings.SaveLocation
            End If

            If dialog.ShowDialog(Me) = DialogResult.OK Then
                _superFolderTextBox.Text = dialog.SelectedPath
            End If
        End Using
    End Sub

    Private Sub SuperTemplateComboBox_SelectedIndexChanged(sender As Object, e As EventArgs)
        Dim selectedItem = TryCast(_superTemplateComboBox.SelectedItem, TemplateListItem)
        Dim selectedTemplateKey = If(selectedItem Is Nothing, String.Empty, selectedItem.TemplateKey)

        If String.Equals(_lastSuperTemplateKey, selectedTemplateKey, StringComparison.OrdinalIgnoreCase) Then
            Return
        End If

        _lastSuperTemplateKey = selectedTemplateKey
        _superFolderTextBox.Clear()
    End Sub
    Private Async Sub SuperUploadButton_Click(sender As Object, e As EventArgs)
        Await RunSuperUploadAsync()
    End Sub

    Private Sub ManageSuperUsersLinkLabel_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs)
        Dim selectedTemplate = TryCast(_superTemplateComboBox.SelectedItem, TemplateListItem)
        Dim selectedTemplateKey = If(selectedTemplate Is Nothing, String.Empty, selectedTemplate.TemplateKey)

        Using manageForm = New ManageSuperUsersForm(_settings, selectedTemplateKey)
            manageForm.ShowDialog(Me)
        End Using

        RefreshSettingsDisplay()
        ApplySuperUserAccess()
    End Sub

    Private Async Function RunSuperUploadAsync() As Task
        Dim selectedTemplate = TryCast(_superTemplateComboBox.SelectedItem, TemplateListItem)
        If selectedTemplate Is Nothing Then
            MessageBox.Show(Me, "Select a template.", "Template Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If String.IsNullOrWhiteSpace(_superFolderTextBox.Text) OrElse Not Directory.Exists(_superFolderTextBox.Text) Then
            MessageBox.Show(Me, "Select a valid local folder to upload.", "Folder Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            _superFolderTextBox.Focus()
            Return
        End If

        Dim repositoryUrl = _settings.GetRepositoryUrlForDimensionsUrl(_settings.DimensionsUrl, selectedTemplate.TemplateKey)
        Dim repositoryBranch = _settings.GetBranchForDimensionsUrl(_settings.DimensionsUrl, selectedTemplate.TemplateKey)
        Dim githubToken = _settings.GetGithubTokenForDimensionsUrl(_settings.DimensionsUrl, selectedTemplate.TemplateKey)

        If String.IsNullOrWhiteSpace(repositoryUrl) Then
            MessageBox.Show(Me, "No GitHub repository is configured for this template.", "Repository Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If String.IsNullOrWhiteSpace(githubToken) Then
            MessageBox.Show(Me, "Save the master GitHub token first.", "Token Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim uploadTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        Dim uploadUser = If(String.IsNullOrWhiteSpace(_authorizedUsername), Environment.UserName, _authorizedUsername)
        Dim userComment = NormalizeCommitComment(_superCommentTextBox.Text)
        Dim commitMessage = "Upload by " & uploadUser & " on " & uploadTimestamp
        If Not String.IsNullOrWhiteSpace(userComment) Then
            commitMessage &= ": " & userComment
        End If

        Dim resyncStructure = _superResyncStructureCheckBox.Checked

        Dim confirmMessage = "Upload files from:" & Environment.NewLine & _superFolderTextBox.Text.Trim() & Environment.NewLine & Environment.NewLine &
            "To template: " & selectedTemplate.ToString() & Environment.NewLine &
            "Branch: " & If(String.IsNullOrWhiteSpace(repositoryBranch), "main", repositoryBranch) & Environment.NewLine & Environment.NewLine &
            "Commit message: " & commitMessage & Environment.NewLine & Environment.NewLine

        If resyncStructure Then
            confirmMessage &= "Complete directory structure resync is selected." & Environment.NewLine &
                "GitHub will be rebuilt to match the selected folder. Existing GitHub files will be removed first, then all selected-folder files will be uploaded again, except protected/skipped files."
        Else
            confirmMessage &= "This uploads matching files and keeps the existing GitHub top-level structure check enabled. Files missing from the selected folder will be deleted from GitHub only after the selected folder matches the repository structure."
        End If

        If MessageBox.Show(Me, confirmMessage, "Confirm Upload", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) <> DialogResult.OK Then
            Return
        End If

        ToggleInputs(False)
        ToggleSuperInputs(False)
        AppLogger.Clear()
        _superProgressBar.Style = ProgressBarStyle.Marquee
        _superProgressBar.MarqueeAnimationSpeed = 35
        _superProgressBar.Value = 0
        _superStatusLabel.ForeColor = Color.DimGray
        _superStatusLabel.Text = "Starting upload..."
        _superCurrentOperationCaptionLabel.Text = "Current operation: Starting upload..."
        AppLogger.Info("Super User upload started. Template: " & selectedTemplate.TemplateKey & "; Folder: " & _superFolderTextBox.Text.Trim())

        Dim uploadLockCreated = False
        Dim uploadSucceeded = False
        Dim uploadSummary As GithubRepositoryUploader.UploadSummary = Nothing
        Dim uploadSummaryText = String.Empty
        Dim uploadHadSkippedFiles = False
        Dim uploadFailureText = String.Empty

        Try
            Dim allowRepositoryStructureReplace = resyncStructure
            Dim uploadCompleted = False

            SetSuperStatus("Creating shared upload lock...")
            Await _settings.CreateTemplateUploadLockAsync(selectedTemplate.TemplateKey, selectedTemplate.ToString(), repositoryUrl, uploadUser)
            uploadLockCreated = True

            If allowRepositoryStructureReplace Then
                AppLogger.Info("Super User upload full directory structure resync option selected.")
                SetSuperUploadProgress(New GithubRepositoryUploader.UploadProgress With {.Message = "Full directory structure resync selected...", .Current = 0, .Total = 0})
            End If

            Do While Not uploadCompleted
                Try
                    uploadSummary = Await GithubRepositoryUploader.UploadDirectoryAsync(
                        repositoryUrl,
                        repositoryBranch,
                        githubToken,
                        _superFolderTextBox.Text.Trim(),
                        commitMessage,
                        AddressOf SetSuperUploadProgress,
                        allowRepositoryStructureReplace)
                    uploadCompleted = True
                Catch structureEx As GithubRepositoryUploader.RepositoryStructureMismatchException When Not allowRepositoryStructureReplace
                    Dim replaceMessage = structureEx.Message & Environment.NewLine & Environment.NewLine &
                        "If this happened because the wrong internal folder was uploaded earlier, you can replace the GitHub repository structure with the selected folder now." & Environment.NewLine & Environment.NewLine &
                        "This will delete files from GitHub that are not in the selected folder. Continue?"

                    If MessageBox.Show(Me, replaceMessage, "Replace GitHub Repository Structure?", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
                        Throw
                    End If

                    allowRepositoryStructureReplace = True
                    AppLogger.Info("User confirmed repository structure replacement for Super User upload.")
                    SetSuperUploadProgress(New GithubRepositoryUploader.UploadProgress With {.Message = "Replacing repository structure with selected folder...", .Current = 0, .Total = 0})
                End Try
            Loop

            _superProgressBar.Style = ProgressBarStyle.Blocks
            _superProgressBar.MarqueeAnimationSpeed = 0
            _superProgressBar.Value = _superProgressBar.Maximum
            _superCurrentOperationCaptionLabel.Text = "Current operation: Finalizing upload..."
            _superStatusLabel.ForeColor = Color.ForestGreen
            _superStatusLabel.Text = "Finalizing upload..."
            uploadSummaryText = "Upload completed successfully. Created: " & uploadSummary.Created & "; Updated: " & uploadSummary.Updated & "; Deleted: " & uploadSummary.Deleted & "; Skipped unchanged: " & uploadSummary.Skipped
            uploadHadSkippedFiles = uploadSummary.Skipped > 0
            uploadSucceeded = True
            AppLogger.Info("Super User upload completed. Created: " & uploadSummary.Created & "; Updated: " & uploadSummary.Updated & "; Deleted: " & uploadSummary.Deleted & "; Skipped unchanged: " & uploadSummary.Skipped)
        Catch ex As Exception
            uploadFailureText = ex.Message
            _superProgressBar.Style = ProgressBarStyle.Blocks
            _superProgressBar.MarqueeAnimationSpeed = 0
            _superProgressBar.Value = 0
            _superCurrentOperationCaptionLabel.Text = "Current operation: Upload failed"
            _superStatusLabel.ForeColor = Color.Firebrick
            _superStatusLabel.Text = ex.Message
            AppLogger.Error("Super User upload failed.", ex)
            MessageBox.Show(Me, ex.Message, "Upload Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try

        If uploadLockCreated Then
            _superCurrentOperationCaptionLabel.Text = "Current operation: Finalizing upload..."
            _superStatusLabel.Text = "Finalizing upload..."
            Await _settings.ClearTemplateUploadLockAsync(selectedTemplate.TemplateKey)

            If uploadSucceeded Then
                _superCurrentOperationCaptionLabel.Text = "Current operation: Upload completed"
                _superStatusLabel.ForeColor = Color.ForestGreen
                _superStatusLabel.Text = uploadSummaryText
            End If
        End If

        If uploadSucceeded Then
            _superResyncStructureCheckBox.Checked = False
            _superFolderTextBox.Clear()
            _superProgressBar.Style = ProgressBarStyle.Blocks
            _superProgressBar.MarqueeAnimationSpeed = 0
            _superProgressBar.Value = _superProgressBar.Maximum
            _superCurrentOperationCaptionLabel.Text = "Current operation: Upload completed"
            _superStatusLabel.ForeColor = Color.ForestGreen
            _superStatusLabel.Text = uploadSummaryText

            If uploadHadSkippedFiles Then
                Dim logMessage = uploadSummaryText & Environment.NewLine & Environment.NewLine &
                    "Skipped unchanged files were written to the app log." & Environment.NewLine &
                    "Open the log file now?"

                If MessageBox.Show(Me, logMessage, "Upload Complete", MessageBoxButtons.YesNo, MessageBoxIcon.Information) = DialogResult.Yes Then
                    OpenLogFile()
                End If
            Else
                MessageBox.Show(Me, uploadSummaryText, "Upload Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If

            _superCurrentOperationCaptionLabel.Text = "Current operation: Upload completed"
            _superStatusLabel.ForeColor = Color.ForestGreen
            _superStatusLabel.Text = uploadSummaryText
        ElseIf Not String.IsNullOrWhiteSpace(uploadFailureText) Then
            _superCurrentOperationCaptionLabel.Text = "Current operation: Upload failed"
            _superStatusLabel.ForeColor = Color.Firebrick
            _superStatusLabel.Text = uploadFailureText
        End If

        ToggleInputs(True)
        ToggleSuperInputs(True)
        UpdateModeUi()
    End Function

    Private Sub OpenLogFile()
        Try
            Dim logPath = AppLogger.GetLogPath()
            If Not File.Exists(logPath) Then
                MessageBox.Show(Me, "Log file was not found:" & Environment.NewLine & logPath, "Log Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Process.Start(New ProcessStartInfo(logPath) With {.UseShellExecute = True})
        Catch ex As Exception
            AppLogger.Error("Could not open log file.", ex)
            MessageBox.Show(Me, ex.Message, "Open Log Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub SetSuperStatus(message As String)
        If InvokeRequired Then
            BeginInvoke(New Action(Of String)(AddressOf SetSuperStatus), message)
            Return
        End If

        _superStatusLabel.Text = message
        _superCurrentOperationCaptionLabel.Text = "Current operation: " & message
        AppLogger.Info("Super User upload status: " & message)
    End Sub

    Private Sub SetSuperUploadProgress(progress As GithubRepositoryUploader.UploadProgress)
        If InvokeRequired Then
            BeginInvoke(New Action(Of GithubRepositoryUploader.UploadProgress)(AddressOf SetSuperUploadProgress), progress)
            Return
        End If

        If progress Is Nothing Then
            Return
        End If

        Dim message = If(progress.Message, String.Empty)
        _superStatusLabel.Text = message
        _superCurrentOperationCaptionLabel.Text = "Current operation: " & message

        If progress.Total > 0 Then
            _superProgressBar.Style = ProgressBarStyle.Blocks
            _superProgressBar.MarqueeAnimationSpeed = 0
            _superProgressBar.Minimum = 0
            _superProgressBar.Maximum = progress.Total
            _superProgressBar.Value = Math.Max(_superProgressBar.Minimum, Math.Min(progress.Current, _superProgressBar.Maximum))
        Else
            _superProgressBar.Style = ProgressBarStyle.Marquee
            _superProgressBar.MarqueeAnimationSpeed = 35
        End If

        AppLogger.Info("Super User upload status: " & message)
    End Sub

    Private Function ShowProjectReadyDialog(targetPath As String) As ProjectReadyChoice
        Dim choice = New ProjectReadyChoice()

        Using dialog As New Form()
            dialog.Text = "Project Ready"
            dialog.StartPosition = FormStartPosition.CenterParent
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog
            dialog.MinimizeBox = False
            dialog.MaximizeBox = False
            dialog.ClientSize = New Size(560, 210)
            AppBrand.ApplyTo(dialog)

            Dim messageLabel = New Label() With {
                .Text = "Project saved to:" & Environment.NewLine & targetPath & Environment.NewLine & Environment.NewLine & "Close Mercury Survey Programming V2 now?",
                .Location = New Point(18, 18),
                .Size = New Size(520, 92)
            }

            Dim openProjectCheckBox = New CheckBox() With {
                .Text = "Open newly created project",
                .Location = New Point(18, 116),
                .Size = New Size(220, 24)
            }

            Dim yesButton = New Button() With {
                .Text = "Yes",
                .DialogResult = DialogResult.Yes,
                .Location = New Point(358, 156),
                .Size = New Size(82, 32)
            }

            Dim noButton = New Button() With {
                .Text = "No",
                .DialogResult = DialogResult.No,
                .Location = New Point(456, 156),
                .Size = New Size(82, 32)
            }

            dialog.Controls.AddRange({messageLabel, openProjectCheckBox, yesButton, noButton})
            dialog.AcceptButton = yesButton
            dialog.CancelButton = noButton

            choice.CloseApplication = dialog.ShowDialog(Me) = DialogResult.Yes
            choice.OpenProject = openProjectCheckBox.Checked
        End Using

        Return choice
    End Function

    Private Sub OpenProjectFolder(targetPath As String)
        Try
            If Not Directory.Exists(targetPath) Then
                MessageBox.Show(Me, "Project folder was not found:" & Environment.NewLine & targetPath, "Open Project Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Process.Start(New ProcessStartInfo(targetPath) With {.UseShellExecute = True})
        Catch ex As Exception
            AppLogger.Error("Could not open project folder.", ex)
            MessageBox.Show(Me, ex.Message, "Open Project Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub ExitButton_Click(sender As Object, e As EventArgs)
        AppExit.Quit(Me)
    End Sub

    Private Sub SetStatus(message As String)
        If InvokeRequired Then
            BeginInvoke(New Action(Of String)(AddressOf SetStatus), message)
            Return
        End If

        _busyBaseStatus = message
        AppLogger.Info("Operation status: " & message)
        _currentOperationCaptionLabel.Text = "Current operation: " & message

        If _isWorking Then
            UpdateWorkingStatus()
        Else
            _statusLabel.Text = message
        End If
    End Sub

    Private Sub StartWorkingAnimation(message As String)
        _isWorking = True
        _busyBaseStatus = message
        _busyStep = 0
        _statusLabel.ForeColor = Color.DimGray
        _currentOperationCaptionLabel.Text = "Current operation: " & message
        _progressBar.Style = ProgressBarStyle.Marquee
        _progressBar.MarqueeAnimationSpeed = 35
        _progressBar.Value = 0
        UpdateWorkingStatus()
        _busyTimer.Start()
    End Sub

    Private Sub StopWorkingAnimation()
        _busyTimer.Stop()
        _isWorking = False
        _progressBar.MarqueeAnimationSpeed = 0
        _progressBar.Style = ProgressBarStyle.Blocks
        _progressBar.Value = _progressBar.Maximum
    End Sub

    Private Sub BusyTimer_Tick(sender As Object, e As EventArgs)
        _busyStep = (_busyStep + 1) Mod 4
        UpdateWorkingStatus()
    End Sub

    Private Sub RefreshTemplateOptions()
        Dim selectedTemplateKey = GetSelectedTemplateKey()
        _templateGroupBox.Controls.Clear()
        _templateRadioButtons.Clear()

        Dim templateKeys = _settings.GetVisibleTemplateKeysForDimensionsUrl(_settings.DimensionsUrl)
        For index As Integer = 0 To templateKeys.Count - 1
            Dim templateKey = templateKeys(index)
            Dim radioButton = New RadioButton() With {
                .Text = _settings.GetTemplateDisplayNameForDimensionsUrl(_settings.DimensionsUrl, templateKey),
                .Tag = templateKey,
                .Location = New Point(18 + ((index Mod 3) * 190), 27 + ((index \ 3) * 26)),
                .Size = New Size(180, 24),
                .Checked = False
            }
            AddHandler radioButton.CheckedChanged, AddressOf TemplateChanged
            _templateRadioButtons.Add(radioButton)
            _templateGroupBox.Controls.Add(radioButton)
        Next

        If _templateRadioButtons.Count > 0 Then
            Dim existingSelection = _templateRadioButtons.FirstOrDefault(Function(button) String.Equals(CStr(button.Tag), selectedTemplateKey, StringComparison.OrdinalIgnoreCase))
            If existingSelection IsNot Nothing Then
                existingSelection.Checked = True
            End If
        End If

        Dim rowCount = Math.Max(1, CInt(Math.Ceiling(Math.Max(1, _templateRadioButtons.Count) / 3.0R)))
        _templateGroupBox.Height = Math.Max(64, 40 + (rowCount * 26))
    End Sub

    Private Sub RefreshSuperTemplateOptions()
        Dim selectedTemplateKey As String = Nothing
        Dim currentSelection = TryCast(_superTemplateComboBox.SelectedItem, TemplateListItem)
        If currentSelection IsNot Nothing Then
            selectedTemplateKey = currentSelection.TemplateKey
        End If

        _superTemplateComboBox.Items.Clear()
        For Each templateKey As String In _settings.GetTemplateKeysForDimensionsUrl(_settings.DimensionsUrl)
            _superTemplateComboBox.Items.Add(New TemplateListItem(templateKey, _settings.GetTemplateDisplayNameForDimensionsUrl(_settings.DimensionsUrl, templateKey)))
        Next

        If _superTemplateComboBox.Items.Count > 0 Then
            For index As Integer = 0 To _superTemplateComboBox.Items.Count - 1
                Dim item = TryCast(_superTemplateComboBox.Items(index), TemplateListItem)
                If item IsNot Nothing AndAlso String.Equals(item.TemplateKey, selectedTemplateKey, StringComparison.OrdinalIgnoreCase) Then
                    _superTemplateComboBox.SelectedIndex = index
                    Return
                End If
            Next

            _superTemplateComboBox.SelectedIndex = 0
        End If
    End Sub

    Private Sub ApplySuperUserAccess()
        Dim shouldShowSuperUserTab = _settings.IsSuperUser(_authorizedUsername)
        If shouldShowSuperUserTab Then
            If Not _tabControl.TabPages.Contains(_superUserTabPage) Then
                _tabControl.TabPages.Add(_superUserTabPage)
            End If
        ElseIf _tabControl.TabPages.Contains(_superUserTabPage) Then
            _tabControl.TabPages.Remove(_superUserTabPage)
        End If

    End Sub

    Private Sub TemplateChanged(sender As Object, e As EventArgs)
        UpdateModeUi()
    End Sub

    Private Sub LayoutActionArea()
        Dim actionTop = If(_copyProjectRadioButton.Checked, 230, _templateGroupBox.Bottom + 16)
        _exitButton.Location = New Point(422, actionTop)
        _runButton.Location = New Point(516, actionTop)
        _currentOperationCaptionLabel.Location = New Point(24, actionTop + 70)
        _progressBar.Location = New Point(24, actionTop + 92)
        _statusLabel.Location = New Point(24, actionTop + 118)

        ClientSize = New Size(680, Math.Max(420, actionTop + 170))
        MinimumSize = New Size(680, ClientSize.Height)
    End Sub

    Private Sub UpdateWorkingStatus()
        Dim message = If(String.IsNullOrWhiteSpace(_busyBaseStatus), "Working", _busyBaseStatus)
        _statusLabel.Text = message.TrimEnd("."c) & New String("."c, _busyStep)
    End Sub

    Private Shared Function NormalizeProjectName(projectName As String, isDemoProject As Boolean) As String
        Dim cleanedName = If(projectName, String.Empty).Trim()
        If isDemoProject OrElse String.IsNullOrWhiteSpace(cleanedName) OrElse cleanedName.StartsWith("MA", StringComparison.OrdinalIgnoreCase) Then
            Return cleanedName
        End If

        Return "MA" & cleanedName
    End Function

    Private Function GetSelectedTemplateKey() As String
        For Each radioButton In _templateRadioButtons
            If radioButton.Checked AndAlso radioButton.Tag IsNot Nothing Then
                Return CStr(radioButton.Tag)
            End If
        Next

        Return String.Empty
    End Function

    Private Sub ToggleInputs(enabled As Boolean)
        _newProjectRadioButton.Enabled = enabled
        _copyProjectRadioButton.Enabled = enabled
        _demoProjectCheckBox.Enabled = enabled
        _templateGroupBox.Enabled = enabled AndAlso _newProjectRadioButton.Checked
        _existingProjectTextBox.Enabled = enabled
        _browseExistingProjectButton.Enabled = enabled
        _repoUrlTextBox.Enabled = enabled
        _projectNameTextBox.Enabled = enabled
        _branchTextBox.Enabled = enabled
        _exitButton.Enabled = True
        _runButton.Enabled = enabled
        _helpOptionsMenuItem.Enabled = enabled
        _helpCheckUpdatesMenuItem.Enabled = enabled
        _helpVersionMenuItem.Enabled = enabled
        _helpUpdateChannelMenuItem.Enabled = enabled
        _helpHealthCheckMenuItem.Enabled = enabled
        _helpSyncLogMenuItem.Enabled = enabled
        _helpTemplateStatusMenuItem.Enabled = enabled
        _helpRepairMenuItem.Enabled = enabled
        _helpBackupMenuItem.Enabled = enabled
    End Sub

    Private Sub ToggleSuperInputs(enabled As Boolean)
        _manageSuperUsersLinkLabel.Enabled = enabled
        _superTemplateComboBox.Enabled = enabled
        _superFolderTextBox.Enabled = enabled
        _superBrowseButton.Enabled = enabled
        _superCommentTextBox.Enabled = enabled
        _superResyncStructureCheckBox.Enabled = enabled
        _superUploadButton.Enabled = enabled
    End Sub

    Private Shared Function NormalizeCommitComment(value As String) As String
        Dim cleaned = If(value, String.Empty).Trim()
        cleaned = String.Join(" ", cleaned.Split(New Char() {Convert.ToChar(13), Convert.ToChar(10), Convert.ToChar(9)}, StringSplitOptions.RemoveEmptyEntries))
        Return cleaned
    End Function

    Private Class ProjectReadyChoice
        Public Property OpenProject As Boolean
        Public Property CloseApplication As Boolean
    End Class

    Private Class TemplateListItem
        Public ReadOnly Property TemplateKey As String
        Private ReadOnly _displayName As String

        Public Sub New(templateKey As String, displayName As String)
            Me.TemplateKey = templateKey
            _displayName = displayName
        End Sub

        Public Overrides Function ToString() As String
            Return If(String.IsNullOrWhiteSpace(_displayName), AppSettings.FormatTemplateDisplayName(TemplateKey), _displayName.Trim())
        End Function
    End Class
End Class
















