Imports System
Imports System.Drawing
Imports System.Windows.Forms

Module Program
    <STAThread>
    Sub Main()
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)

        AppLogger.Info("Application started. Log file: " & AppLogger.GetLogPath())

        If AppUpdater.CheckAndRunUpdateIfAvailable(Nothing) Then
            AppLogger.Info("Application closed to install update.")
            Application.Exit()
            Return
        End If

        Dim settings = AppSettings.Load()

        Try
            If settings.SyncRepositoryMappingsFromGithubAsync().GetAwaiter().GetResult() Then
                AppLogger.Info("Repository configuration synced from GitHub.")
            End If
        Catch ex As Exception
            AppLogger.Error("Could not sync repository configuration from GitHub.", ex)
        End Try

        If settings.IsOptionsIncomplete() Then
            Using setupForm = New SetupForm(settings, requireValues:=True)
                If setupForm.ShowDialog() <> DialogResult.OK Then
                    AppLogger.Info("Application closed before setup was completed.")
                    Return
                End If
            End Using
        End If

        Dim authorizedUsername As String
        Using loginForm = New LoginForm(settings)
            If loginForm.ShowDialog() <> DialogResult.OK Then
                AppLogger.Info("Application closed before login was authorized.")
                Return
            End If

            authorizedUsername = loginForm.AuthorizedUsername
        End Using

        EnsureMasterTokenIsAvailable(settings)

        Try
            If settings.SyncRepositoryMappingsFromGithubAsync().GetAwaiter().GetResult() Then
                AppLogger.Info("Repository configuration synced from GitHub after login.")
            End If

            Dim importedTemplates = settings.MergeAllTemplateBranchesFromGithubAsync().GetAwaiter().GetResult()
            If importedTemplates > 0 Then
                AppLogger.Info("Template branch list imported after login. Added: " & importedTemplates.ToString(Globalization.CultureInfo.InvariantCulture))
            End If
        Catch ex As Exception
            AppLogger.Error("Could not sync template branch list after login.", ex)
        End Try

        Try
            If settings.SyncSuperUsersFromGithubAsync().GetAwaiter().GetResult() Then
                AppLogger.Info("Superuser list synced from GitHub.")
            End If
        Catch ex As Exception
            AppLogger.Error("Could not sync superuser list from GitHub.", ex)
        End Try

        AppLogger.Info("Login authorized. Opening main form.")
        Try
            Application.Run(New MainForm(settings, authorizedUsername))
        Finally
            AppSettings.DeleteTransientRepositoryJsonCaches()
        End Try
        AppLogger.Info("Application closed.")
    End Sub

    Private Sub EnsureMasterTokenIsAvailable(settings As AppSettings)
        If settings Is Nothing OrElse settings.HasMasterRepositoryGithubTokenForDimensionsUrl(settings.DimensionsUrl) Then
            Return
        End If

        Using promptForm = New Form()
            promptForm.Text = "Master GitHub Token Required"
            AppBrand.ApplyTo(promptForm)
            promptForm.StartPosition = FormStartPosition.CenterScreen
            promptForm.FormBorderStyle = FormBorderStyle.FixedDialog
            promptForm.MaximizeBox = False
            promptForm.MinimizeBox = False
            promptForm.ClientSize = New Size(560, 230)

            Dim messageLabel = New Label() With {
                .Text = "No master GitHub token is saved for this Dimensions URL." & Environment.NewLine &
                    "Paste the master repository token so templates can sync for this user.",
                .Location = New Point(18, 16),
                .Size = New Size(520, 52)
            }

            Dim urlLabel = New Label() With {.Text = "Dimensions URL", .Location = New Point(18, 82), .Size = New Size(120, 24)}
            Dim urlTextBox = New TextBox() With {
                .Text = settings.DimensionsUrl,
                .Location = New Point(142, 78),
                .Size = New Size(396, 24),
                .ReadOnly = True
            }

            Dim tokenLabel = New Label() With {.Text = "Master Token", .Location = New Point(18, 122), .Size = New Size(120, 24)}
            Dim tokenTextBox = New TextBox() With {
                .Location = New Point(142, 118),
                .Size = New Size(396, 24),
                .UseSystemPasswordChar = True
            }

            Dim saveButton = New Button() With {.Text = "Save", .Location = New Point(366, 174), .Size = New Size(82, 30)}
            Dim skipButton = New Button() With {.Text = "Skip", .Location = New Point(456, 174), .Size = New Size(82, 30)}

            AddHandler saveButton.Click, Sub()
                                             If String.IsNullOrWhiteSpace(tokenTextBox.Text) Then
                                                 MessageBox.Show(promptForm, "Paste the master GitHub token.", "Token Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                                 tokenTextBox.Focus()
                                                 Return
                                             End If

                                             Try
                                                 settings.SetMasterRepositoryGithubTokenForDimensionsUrl(settings.DimensionsUrl, tokenTextBox.Text)
                                                 settings.SetSharedConfigurationGithubToken(tokenTextBox.Text)
                                                 settings.Save()
                                                 tokenTextBox.Clear()
                                                 AppLogger.Info("Master GitHub token saved during login startup prompt.")
                                                 promptForm.DialogResult = DialogResult.OK
                                                 promptForm.Close()
                                             Catch ex As Exception
                                                 AppLogger.Error("Could not save master GitHub token during login startup prompt.", ex)
                                                 MessageBox.Show(promptForm, ex.Message, "Token Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                             End Try
                                         End Sub

            AddHandler skipButton.Click, Sub()
                                             AppLogger.Info("User skipped master GitHub token prompt during login startup.")
                                             promptForm.DialogResult = DialogResult.Cancel
                                             promptForm.Close()
                                         End Sub

            promptForm.AcceptButton = saveButton
            promptForm.CancelButton = skipButton
            promptForm.Controls.AddRange({messageLabel, urlLabel, urlTextBox, tokenLabel, tokenTextBox, saveButton, skipButton})
            promptForm.ShowDialog()
        End Using
    End Sub
End Module



