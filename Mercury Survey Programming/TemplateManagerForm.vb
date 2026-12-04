Imports System
Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms

Public Class TemplateManagerForm
    Inherits Form

    Private ReadOnly _settings As AppSettings
    Private ReadOnly _dimensionsUrlComboBox As New ComboBox()
    Private ReadOnly _templatesListBox As New ListBox()
    Private ReadOnly _templateKeyTextBox As New TextBox()
    Private ReadOnly _displayNameTextBox As New TextBox()
    Private ReadOnly _repositoryUrlTextBox As New TextBox()
    Private ReadOnly _branchTextBox As New TextBox()
    Private ReadOnly _oldMddNameTextBox As New TextBox()
    Private ReadOnly _visibleCheckBox As New CheckBox()
    Private ReadOnly _newButton As New Button()
    Private ReadOnly _saveButton As New Button()
    Private ReadOnly _deleteButton As New Button()
    Private ReadOnly _moveUpButton As New Button()
    Private ReadOnly _moveDownButton As New Button()
    Private ReadOnly _closeButton As New Button()
    Private ReadOnly _cancelButton As New Button()
    Private ReadOnly _statusLabel As New Label()
    Private _hasChanges As Boolean
    Private _allowClose As Boolean
    Private _isClosing As Boolean
    Private _isSyncing As Boolean
    Private _syncRequestedClose As Boolean

    Public Sub New(settings As AppSettings)
        _settings = settings
        BuildLayout()
        LoadSettingsIntoControls()
        AddHandler Shown, AddressOf TemplateManagerForm_Shown
        AddHandler FormClosing, AddressOf TemplateManagerForm_FormClosing
    End Sub

    Private Sub BuildLayout()
        Text = "Manage Templates"
        AppBrand.ApplyTo(Me)
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ClientSize = New Size(720, 460)

        Dim titleLabel = New Label() With {
            .Text = "Manage Templates",
            .Font = New Font(Font.FontFamily, 13.0F, FontStyle.Bold),
            .AutoSize = True,
            .Location = New Point(22, 18)
        }

        AddLabel("Dimensions URL", 24, 62)
        _dimensionsUrlComboBox.Location = New Point(150, 58)
        _dimensionsUrlComboBox.Size = New Size(532, 24)
        _dimensionsUrlComboBox.DropDownStyle = ComboBoxStyle.DropDownList
        AddHandler _dimensionsUrlComboBox.SelectedIndexChanged, AddressOf DimensionsUrlChanged

        AddLabel("Templates", 24, 102)
        _templatesListBox.Location = New Point(150, 100)
        _templatesListBox.Size = New Size(206, 188)
        AddHandler _templatesListBox.SelectedIndexChanged, AddressOf TemplateSelectionChanged

        AddLabel("Template Name", 376, 102)
        _templateKeyTextBox.Location = New Point(494, 98)
        _templateKeyTextBox.Size = New Size(188, 24)
        AddHandler _templateKeyTextBox.TextChanged, AddressOf TemplateKeyTextChanged

        AddLabel("Display Name", 376, 140)
        _displayNameTextBox.Location = New Point(494, 136)
        _displayNameTextBox.Size = New Size(188, 24)

        AddLabel("Master Repo URL", 376, 178)
        _repositoryUrlTextBox.Location = New Point(494, 174)
        _repositoryUrlTextBox.Size = New Size(188, 24)
        _repositoryUrlTextBox.ReadOnly = True
        _repositoryUrlTextBox.BackColor = SystemColors.Control

        AddLabel("Branch", 376, 216)
        _branchTextBox.Location = New Point(494, 212)
        _branchTextBox.Size = New Size(188, 24)
        _branchTextBox.ReadOnly = True
        _branchTextBox.BackColor = SystemColors.Control

        AddLabel("Old MDD Name", 376, 254)
        _oldMddNameTextBox.Location = New Point(494, 250)
        _oldMddNameTextBox.Size = New Size(188, 24)

        AddLabel("Show", 376, 292)
        _visibleCheckBox.Text = "Show in Project tab"
        _visibleCheckBox.Location = New Point(494, 288)
        _visibleCheckBox.Size = New Size(188, 24)
        _visibleCheckBox.Checked = True

        _newButton.Text = "New"
        _newButton.Location = New Point(150, 340)
        _newButton.Size = New Size(66, 30)
        AddHandler _newButton.Click, AddressOf NewButton_Click

        _saveButton.Text = "Save"
        _saveButton.Location = New Point(224, 340)
        _saveButton.Size = New Size(66, 30)
        AddHandler _saveButton.Click, AddressOf SaveButton_Click

        _deleteButton.Text = "Delete"
        _deleteButton.Location = New Point(298, 340)
        _deleteButton.Size = New Size(66, 30)
        AddHandler _deleteButton.Click, AddressOf DeleteButton_Click

        _moveUpButton.Text = "Move Up"
        _moveUpButton.Location = New Point(150, 296)
        _moveUpButton.Size = New Size(82, 30)
        AddHandler _moveUpButton.Click, AddressOf MoveTemplateUpButton_Click

        _moveDownButton.Text = "Move Down"
        _moveDownButton.Location = New Point(240, 296)
        _moveDownButton.Size = New Size(92, 30)
        AddHandler _moveDownButton.Click, AddressOf MoveTemplateDownButton_Click

        _closeButton.Text = "Sync && Close"
        _closeButton.Location = New Point(504, 414)
        _closeButton.Size = New Size(94, 30)
        AddHandler _closeButton.Click, AddressOf SyncAndCloseButton_Click

        _cancelButton.Text = "Cancel"
        _cancelButton.Location = New Point(608, 414)
        _cancelButton.Size = New Size(74, 30)
        AddHandler _cancelButton.Click, AddressOf CancelButton_Click

        _statusLabel.Location = New Point(24, 390)
        _statusLabel.Size = New Size(560, 54)
        _statusLabel.ForeColor = Color.DimGray

        AcceptButton = _saveButton
        CancelButton = _cancelButton

        Controls.AddRange({
            titleLabel,
            _dimensionsUrlComboBox,
            _templatesListBox,
            _templateKeyTextBox,
            _displayNameTextBox,
            _repositoryUrlTextBox,
            _branchTextBox,
            _oldMddNameTextBox,
            _visibleCheckBox,
            _newButton,
            _saveButton,
            _deleteButton,
            _moveUpButton,
            _moveDownButton,
            _closeButton,
            _cancelButton,
            _statusLabel
        })
    End Sub

    Private Sub AddLabel(text As String, x As Integer, y As Integer)
        Controls.Add(New Label() With {.Text = text, .Location = New Point(x, y), .Size = New Size(118, 24)})
    End Sub

    Private Sub LoadSettingsIntoControls()
        _settings.ApplyDefaults()
        _dimensionsUrlComboBox.Items.Clear()

        For Each url As String In _settings.DimensionsUrls
            _dimensionsUrlComboBox.Items.Add(url)
        Next

        If _dimensionsUrlComboBox.Items.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(_settings.DimensionsUrl) Then
            _dimensionsUrlComboBox.Items.Add(_settings.DimensionsUrl)
        End If

        _dimensionsUrlComboBox.Text = _settings.DimensionsUrl
        If _dimensionsUrlComboBox.SelectedIndex < 0 AndAlso _dimensionsUrlComboBox.Items.Count > 0 Then
            _dimensionsUrlComboBox.SelectedIndex = 0
        End If

        RefreshTemplateList()
    End Sub

    Private Async Sub TemplateManagerForm_Shown(sender As Object, e As EventArgs)
        If _hasChanges Then
            Return
        End If

        _isSyncing = True
        ToggleInputs(False)
        Try
            Await PullLatestTemplateListFromGithubAsync(False)
        Finally
            _isSyncing = False
            ToggleInputs(True)
        End Try
    End Sub
    Private Sub DimensionsUrlChanged(sender As Object, e As EventArgs)
        RefreshTemplateList()
    End Sub

    Private Sub RefreshTemplateList(Optional selectedTemplateKey As String = Nothing)
        _templatesListBox.Items.Clear()

        For Each templateKey As String In _settings.GetTemplateKeysForDimensionsUrl(_dimensionsUrlComboBox.Text)
            Dim templateInfo = _settings.GetTemplateInfoForDimensionsUrl(_dimensionsUrlComboBox.Text, templateKey)
            Dim displayName = _settings.GetTemplateDisplayNameForDimensionsUrl(_dimensionsUrlComboBox.Text, templateKey)
            _templatesListBox.Items.Add(New TemplateListItem(templateKey, displayName, If(templateInfo Is Nothing, True, templateInfo.Visible)))
        Next

        If _templatesListBox.Items.Count > 0 Then
            For index As Integer = 0 To _templatesListBox.Items.Count - 1
                Dim item = TryCast(_templatesListBox.Items(index), TemplateListItem)
                If item IsNot Nothing AndAlso String.Equals(item.TemplateKey, selectedTemplateKey, StringComparison.OrdinalIgnoreCase) Then
                    _templatesListBox.SelectedIndex = index
                    Return
                End If
            Next

            _templatesListBox.SelectedIndex = 0
        Else
            ClearTemplateFields()
            UpdateReorderButtonState()
        End If
    End Sub

    Private Sub TemplateSelectionChanged(sender As Object, e As EventArgs)
        Dim item = TryCast(_templatesListBox.SelectedItem, TemplateListItem)
        If item Is Nothing Then
            ClearTemplateFields()
            UpdateReorderButtonState()
            Return
        End If

        Dim templateInfo = _settings.GetTemplateInfoForDimensionsUrl(_dimensionsUrlComboBox.Text, item.TemplateKey)
        _templateKeyTextBox.Text = item.TemplateKey
        _templateKeyTextBox.ReadOnly = False
        _displayNameTextBox.Text = _settings.GetTemplateDisplayNameForDimensionsUrl(_dimensionsUrlComboBox.Text, item.TemplateKey)
        _repositoryUrlTextBox.Text = _settings.GetMasterRepositoryUrlForDimensionsUrl(_dimensionsUrlComboBox.Text)
        UpdateBranchFromTemplateName()
        _oldMddNameTextBox.Text = If(templateInfo Is Nothing, String.Empty, templateInfo.OldMddName)
        _visibleCheckBox.Checked = templateInfo Is Nothing OrElse templateInfo.Visible
        UpdateReorderButtonState()
        SetStatus("Edit details or rename the template. The master repository token is managed separately.", False)
    End Sub

    Private Sub TemplateKeyTextChanged(sender As Object, e As EventArgs)
        UpdateBranchFromTemplateName()
    End Sub

    Private Sub NewButton_Click(sender As Object, e As EventArgs)
        _templatesListBox.ClearSelected()
        ClearTemplateFields()
        _templateKeyTextBox.ReadOnly = False
        UpdateBranchFromTemplateName()
        _templateKeyTextBox.Focus()
        SetStatus("Enter a template name and old MDD name. Branch is created from the template name.", False)
    End Sub

    Private Async Sub SaveButton_Click(sender As Object, e As EventArgs)
        Dim selectedItem = TryCast(_templatesListBox.SelectedItem, TemplateListItem)
        Dim isNewTemplate = selectedItem Is Nothing
        Dim oldTemplateKey = If(isNewTemplate, String.Empty, selectedItem.TemplateKey)
        Dim templateKey = AppSettings.NormalizeTemplateKey(_templateKeyTextBox.Text)
        Dim templateBranch = GetTemplateBranchName(templateKey)
        Dim isRename = Not isNewTemplate AndAlso Not String.Equals(oldTemplateKey, templateKey, StringComparison.OrdinalIgnoreCase)
        Dim displayName = _displayNameTextBox.Text.Trim()

        If String.IsNullOrWhiteSpace(templateKey) Then
            MessageBox.Show(Me, "Enter a template name.", "Template Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            _templateKeyTextBox.Focus()
            Return
        End If

        If String.IsNullOrWhiteSpace(displayName) Then
            MessageBox.Show(Me, "Enter a display name.", "Display Name Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            _displayNameTextBox.Focus()
            Return
        End If

        For Each existingTemplateKey As String In _settings.GetTemplateKeysForDimensionsUrl(_dimensionsUrlComboBox.Text)
            If Not String.Equals(existingTemplateKey, oldTemplateKey, StringComparison.OrdinalIgnoreCase) Then
                Dim existingDisplayName = _settings.GetTemplateDisplayNameForDimensionsUrl(_dimensionsUrlComboBox.Text, existingTemplateKey)
                If String.Equals(If(existingDisplayName, String.Empty).Trim(), displayName, StringComparison.OrdinalIgnoreCase) Then
                    MessageBox.Show(Me, "Another template already uses this display name. Enter a unique display name.", "Display Name Exists", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    _displayNameTextBox.Focus()
                    Return
                End If
            End If
        Next

        If String.IsNullOrWhiteSpace(_repositoryUrlTextBox.Text) Then
            MessageBox.Show(Me, "Enter the master GitHub repository URL.", "Repository Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            _repositoryUrlTextBox.Focus()
            Return
        End If

        Try
            Dim oldInfo = If(isNewTemplate, Nothing, _settings.GetTemplateInfoForDimensionsUrl(_dimensionsUrlComboBox.Text, oldTemplateKey))
            Dim targetInfo = _settings.GetTemplateInfoForDimensionsUrl(_dimensionsUrlComboBox.Text, templateKey)

            If (isNewTemplate OrElse isRename) AndAlso targetInfo IsNot Nothing Then
                MessageBox.Show(Me, "A template with this name already exists.", "Template Exists", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                _templateKeyTextBox.Focus()
                Return
            End If

            Dim compareInfo = If(isRename, oldInfo, targetInfo)
            Dim currentMasterRepositoryUrl = _settings.GetMasterRepositoryUrlForDimensionsUrl(_dimensionsUrlComboBox.Text)
            If Not isRename AndAlso compareInfo IsNot Nothing AndAlso
                String.Equals(currentMasterRepositoryUrl, _repositoryUrlTextBox.Text.Trim(), StringComparison.OrdinalIgnoreCase) AndAlso
                String.Equals(If(compareInfo.DisplayName, String.Empty), displayName, StringComparison.Ordinal) AndAlso
                String.Equals(If(compareInfo.OldMddName, String.Empty), _oldMddNameTextBox.Text.Trim(), StringComparison.Ordinal) AndAlso
                String.Equals(If(compareInfo.Branch, String.Empty), templateBranch, StringComparison.OrdinalIgnoreCase) AndAlso
                compareInfo.Visible = _visibleCheckBox.Checked Then
                SetStatus("No template changes to sync.", False)
                Return
            End If

            _settings.SetTemplateForDimensionsUrl(
                _dimensionsUrlComboBox.Text,
                templateKey,
                _repositoryUrlTextBox.Text,
                _oldMddNameTextBox.Text,
                templateBranch,
                String.Empty,
                keepExistingTokenWhenBlank:=True,
                visible:=_visibleCheckBox.Checked,
                displayName:=displayName)

            If isRename Then
                _settings.RemoveTemplateForDimensionsUrl(_dimensionsUrlComboBox.Text, oldTemplateKey)
            End If

            _settings.Save()
            _hasChanges = True
            RefreshTemplateList(templateKey)
            SetStatus("Template saved. Syncing display name to GitHub...", False)

            If Await SyncTemplatesAsync(templateKey) Then
                _hasChanges = False
                RefreshTemplateList()
                _templatesListBox.ClearSelected()
                ClearTemplateFields()
                _templateKeyTextBox.Focus()
                SetStatus("Template saved and synced to GitHub.", False)
            Else
                SetStatus("Template saved locally, but GitHub sync did not complete.", True)
            End If
        Catch ex As Exception
            SetStatus(ex.Message, True)
            MessageBox.Show(Me, ex.Message, "Template Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Async Sub DeleteButton_Click(sender As Object, e As EventArgs)
        Dim selectedItem = TryCast(_templatesListBox.SelectedItem, TemplateListItem)
        If selectedItem Is Nothing Then
            MessageBox.Show(Me, "Select a template to delete.", "Template Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If MessageBox.Show(Me, "Delete this template?" & Environment.NewLine & Environment.NewLine & selectedItem.ToString(), "Delete Template", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If

        Try
            Dim deletedTemplateKey = selectedItem.TemplateKey
            _settings.RemoveTemplateForDimensionsUrl(_dimensionsUrlComboBox.Text, deletedTemplateKey)
            _settings.Save()
            _hasChanges = True
            RefreshTemplateList()
            SetStatus("Template deleted locally. Syncing to GitHub...", False)

            If Await SyncTemplatesAsync(deletedTemplateKey) Then
                _hasChanges = False
                RefreshTemplateList()
                SetStatus("Template deleted and synced to GitHub.", False)
            Else
                SetStatus("Template deleted locally, but GitHub sync did not complete.", True)
            End If
        Catch ex As Exception
            SetStatus(ex.Message, True)
            MessageBox.Show(Me, ex.Message, "Template Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub MoveTemplateUpButton_Click(sender As Object, e As EventArgs)
        MoveSelectedTemplate(-1)
    End Sub

    Private Sub MoveTemplateDownButton_Click(sender As Object, e As EventArgs)
        MoveSelectedTemplate(1)
    End Sub

    Private Function MoveSelectedTemplate(moveOffset As Integer) As Boolean
        Dim selectedItem = TryCast(_templatesListBox.SelectedItem, TemplateListItem)
        If selectedItem Is Nothing Then
            MessageBox.Show(Me, "Select a template to reorder.", "Template Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return False
        End If

        Try
            If Not _settings.MoveTemplateForDimensionsUrl(_dimensionsUrlComboBox.Text, selectedItem.TemplateKey, moveOffset) Then
                UpdateReorderButtonState()
                Return False
            End If

            _settings.Save()
            _hasChanges = True
            RefreshTemplateList(selectedItem.TemplateKey)
            SetStatus("Template order changed. Click Sync & Close to update GitHub.", False)
            Return True
        Catch ex As Exception
            SetStatus(ex.Message, True)
            MessageBox.Show(Me, ex.Message, "Template Order Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return False
        End Try
    End Function

    Private Sub SyncAndCloseButton_Click(sender As Object, e As EventArgs)
        _syncRequestedClose = True
        Close()
    End Sub

    Private Async Function PromptToSyncPendingChangesAsync() As Task(Of Boolean)
        If Not _hasChanges Then
            Return True
        End If

        Dim result = MessageBox.Show(Me,
            "You have template changes that are not synced to GitHub yet." & Environment.NewLine & Environment.NewLine &
            "Click Yes to sync now, or No to keep this window open.",
            "Unsynced Template Changes",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button1)

        If result <> DialogResult.Yes Then
            SetStatus("Unsynced changes are still pending. Click Sync & Close to update GitHub.", True)
            Return False
        End If

        If Await SyncTemplatesAsync() Then
            _hasChanges = False
            Return True
        End If

        Return False
    End Function

    Private Async Sub CancelButton_Click(sender As Object, e As EventArgs)
        If _isSyncing Then
            MessageBox.Show(Me, "Template sync is still running. Please wait for it to finish.", "Sync In Progress", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        If _hasChanges Then
            Await PromptToSyncPendingChangesAsync()
            Return
        End If

        _allowClose = True
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
    Private Async Sub TemplateManagerForm_FormClosing(sender As Object, e As FormClosingEventArgs)
        If _isSyncing Then
            e.Cancel = True
            SetStatus("Template sync is still running. Please wait for it to finish.", False)
            Return
        End If

        If _allowClose OrElse Not _hasChanges Then
            Return
        End If

        If _isClosing Then
            e.Cancel = True
            Return
        End If

        e.Cancel = True
        _isClosing = True

        Try
            If _syncRequestedClose Then
                If Await SyncTemplatesAsync() Then
                    _hasChanges = False
                    _allowClose = True
                    DialogResult = DialogResult.OK
                    Close()
                End If
            ElseIf Await PromptToSyncPendingChangesAsync() Then
                _allowClose = True
                DialogResult = DialogResult.OK
                Close()
            End If
        Finally
            _syncRequestedClose = False
            _isClosing = False
        End Try
    End Sub

    Private Async Function SyncTemplatesAsync(Optional templateKey As String = "classic") As Task(Of Boolean)
        _isSyncing = True
        ToggleInputs(False)
        SetStatus("Syncing templates to GitHub...", False)

        Try
            Dim syncException As Exception = Nothing

            Try
                Await _settings.UploadRepositoryMappingsToGithubAsync(templateKey)
                Await PullLatestTemplateListFromGithubAsync(True)
                AppLogger.Info("Template list synced to GitHub and refreshed from GitHub.")
                Return True
            Catch ex As Exception
                syncException = ex
            End Try

            If IsSharedConfigurationCredentialError(syncException) Then
                Dim token = PromptForSharedConfigurationToken()
                If Not String.IsNullOrWhiteSpace(token) Then
                    Try
                        _settings.SetMasterRepositoryGithubTokenForDimensionsUrl(_dimensionsUrlComboBox.Text, token)
                        _settings.SetSharedConfigurationGithubToken(token)
                        _settings.Save()
                        Await _settings.UploadRepositoryMappingsToGithubAsync(templateKey)
                        Await PullLatestTemplateListFromGithubAsync(True)
                        AppLogger.Info("Template list synced to GitHub and refreshed after master repository shared-branch token update.")
                        Return True
                    Catch retryEx As Exception
                        syncException = retryEx
                    End Try
                End If
            End If

            SetStatus(syncException.Message, True)
            AppLogger.Error("Template list sync failed.", syncException)
            MessageBox.Show(Me, GetFriendlySyncError(syncException), "Template Sync Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return False
        Finally
            _isSyncing = False
            ToggleInputs(True)
        End Try
    End Function

    Private Async Function PullLatestTemplateListFromGithubAsync(showErrors As Boolean) As Task(Of Boolean)
        SetStatus("Pulling latest template list from GitHub...", False)

        Dim pulledMappings As Boolean = False
        Dim importedBranches As Integer = 0
        Dim refreshError As Exception = Nothing

        Try
            pulledMappings = Await _settings.SyncRepositoryMappingsFromGithubAsync()
        Catch ex As Exception
            refreshError = ex
            AppLogger.Error("Could not refresh template mapping JSON from GitHub.", ex)
        End Try

        Try
            importedBranches = Await _settings.MergeAllTemplateBranchesFromGithubAsync()
        Catch ex As Exception
            If refreshError Is Nothing Then
                refreshError = ex
            End If

            AppLogger.Error("Could not import template branches from GitHub.", ex)
        End Try

        LoadSettingsIntoControls()

        If importedBranches > 0 Then
            Try
                Await _settings.UploadRepositoryMappingsToGithubAsync("classic")
                AppLogger.Info("Template metadata synced to GitHub after branch import.")
            Catch syncEx As Exception
                AppLogger.Error("Could not sync imported template metadata to GitHub.", syncEx)
            End Try

            SetStatus("Template list refreshed from GitHub. Imported " & importedBranches.ToString(Globalization.CultureInfo.InvariantCulture) & " branch template(s).", False)
            AppLogger.Info("Template list refreshed from GitHub with branch import.")
            Return True
        End If

        If pulledMappings Then
            SetStatus("Template list refreshed from GitHub.", False)
            AppLogger.Info("Template list refreshed from GitHub.")
            Return True
        End If

        If refreshError IsNot Nothing Then
            SetStatus("Template list loaded locally. GitHub refresh failed: " & refreshError.Message, showErrors)
            Return False
        End If

        SetStatus("Template list loaded from local settings.", False)
        AppLogger.Info("Template list refresh used local settings because GitHub did not return mappings or branch templates.")
        Return False
    End Function
    Private Function PromptForSharedConfigurationToken() As String
        Using promptForm = New Form()
            promptForm.Text = "Master GitHub Token"
            AppBrand.ApplyTo(promptForm)
            promptForm.StartPosition = FormStartPosition.CenterParent
            promptForm.FormBorderStyle = FormBorderStyle.FixedDialog
            promptForm.MaximizeBox = False
            promptForm.MinimizeBox = False
            promptForm.ClientSize = New Size(560, 178)

            Dim messageLabel = New Label() With {
                .Text = "The saved master GitHub token is missing or was rejected." & Environment.NewLine &
                    "Paste the master repository token with Contents read/write access.",
                .Location = New Point(18, 16),
                .Size = New Size(520, 48)
            }

            Dim tokenTextBox = New TextBox() With {
                .Location = New Point(18, 76),
                .Size = New Size(520, 24),
                .UseSystemPasswordChar = True
            }

            Dim saveButton = New Button() With {.Text = "Save and Retry", .Location = New Point(326, 124), .Size = New Size(112, 30)}
            Dim cancelButton = New Button() With {.Text = "Cancel", .Location = New Point(456, 124), .Size = New Size(82, 30)}

            AddHandler saveButton.Click, Sub()
                                             If String.IsNullOrWhiteSpace(tokenTextBox.Text) Then
                                                 MessageBox.Show(promptForm, "Paste the master GitHub token.", "Token Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                                 tokenTextBox.Focus()
                                                 Return
                                             End If

                                             promptForm.DialogResult = DialogResult.OK
                                             promptForm.Close()
                                         End Sub
            AddHandler cancelButton.Click, Sub()
                                               promptForm.DialogResult = DialogResult.Cancel
                                               promptForm.Close()
                                           End Sub

            promptForm.AcceptButton = saveButton
            promptForm.CancelButton = cancelButton
            promptForm.Controls.AddRange({messageLabel, tokenTextBox, saveButton, cancelButton})

            If promptForm.ShowDialog(Me) = DialogResult.OK Then
                Return tokenTextBox.Text.Trim()
            End If
        End Using

        Return String.Empty
    End Function

    Private Shared Function IsSharedConfigurationCredentialError(ex As Exception) As Boolean
        Dim message = If(ex Is Nothing, String.Empty, ex.Message)
        Return message.IndexOf("No shared-branch GitHub write credential is available", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            message.IndexOf("HTTP 401", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            message.IndexOf("Bad credentials", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            (message.IndexOf("HTTP 403", StringComparison.OrdinalIgnoreCase) >= 0 AndAlso
             (message.IndexOf("repositories.json", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
              message.IndexOf("Resource not accessible", StringComparison.OrdinalIgnoreCase) >= 0))
    End Function

    Private Shared Function GetFriendlySyncError(ex As Exception) As String
        If IsSharedConfigurationCredentialError(ex) Then
            Return "The master repository shared-branch token is missing or was rejected by GitHub." & Environment.NewLine & Environment.NewLine &
                "Use a GitHub token that has write access to the configured master repository shared branch and Contents read/write permission." & Environment.NewLine & Environment.NewLine &
                "Original error: " & ex.Message
        End If

        Return ex.Message
    End Function

    Private Sub UpdateReorderButtonState()
        Dim hasSelection = _templatesListBox.SelectedIndex >= 0
        _moveUpButton.Enabled = Not _isSyncing AndAlso hasSelection AndAlso _templatesListBox.SelectedIndex > 0
        _moveDownButton.Enabled = Not _isSyncing AndAlso hasSelection AndAlso _templatesListBox.SelectedIndex < _templatesListBox.Items.Count - 1
    End Sub
    Private Sub ClearTemplateFields()
        _templateKeyTextBox.Text = String.Empty
        _templateKeyTextBox.ReadOnly = False
        _displayNameTextBox.Text = String.Empty
        _repositoryUrlTextBox.Text = _settings.GetMasterRepositoryUrlForDimensionsUrl(_dimensionsUrlComboBox.Text)
        UpdateBranchFromTemplateName()
        _oldMddNameTextBox.Text = String.Empty
        _visibleCheckBox.Checked = True
    End Sub

    Private Sub UpdateBranchFromTemplateName()
        _branchTextBox.Text = GetTemplateBranchName(AppSettings.NormalizeTemplateKey(_templateKeyTextBox.Text))
    End Sub

    Private Shared Function GetTemplateBranchName(templateKey As String) As String
        Return If(templateKey, String.Empty).Trim()
    End Function

    Private Sub ToggleInputs(enabled As Boolean)
        _dimensionsUrlComboBox.Enabled = enabled
        _templatesListBox.Enabled = enabled
        _templateKeyTextBox.Enabled = enabled
        _displayNameTextBox.Enabled = enabled
        _repositoryUrlTextBox.Enabled = enabled
        _branchTextBox.Enabled = enabled
        _oldMddNameTextBox.Enabled = enabled
        _visibleCheckBox.Enabled = enabled
        _newButton.Enabled = enabled
        _saveButton.Enabled = enabled
        _deleteButton.Enabled = enabled
        _moveUpButton.Enabled = enabled
        _moveDownButton.Enabled = enabled
        If enabled Then
            UpdateReorderButtonState()
        End If
        _closeButton.Enabled = enabled
        _cancelButton.Enabled = enabled
    End Sub

    Private Sub SetStatus(message As String, isError As Boolean)
        _statusLabel.ForeColor = If(isError, Color.Firebrick, Color.DimGray)
        _statusLabel.Text = message
    End Sub

    Private Class TemplateListItem
        Public ReadOnly Property TemplateKey As String
        Private ReadOnly _displayName As String
        Private ReadOnly _visible As Boolean

        Public Sub New(templateKey As String, displayName As String, visible As Boolean)
            Me.TemplateKey = templateKey
            _displayName = displayName
            _visible = visible
        End Sub

        Public Overrides Function ToString() As String
            Dim displayName = If(String.IsNullOrWhiteSpace(_displayName), AppSettings.FormatTemplateDisplayName(TemplateKey), _displayName.Trim())

            If Not _visible Then
                displayName &= " (hidden)"
            End If

            Return displayName
        End Function
    End Class
End Class

















