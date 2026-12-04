Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Reflection
Imports System.Security.Cryptography
Imports System.Text.RegularExpressions
Imports System.Text
Imports System.Threading.Tasks

Public Class AppSettings
    Private Const DefaultDimensionsRepositoryHost As String = "dimensions5.mercuryanalytics.com"
    Private Const DefaultClassicRepositoryUrl As String = "https://github.com/praneetpant/MercurySurveyTemplates.git"
    Private Const DefaultModernRepositoryUrl As String = "https://github.com/praneetpant/MercurySurveyTemplates.git"
    Private Const DefaultClassicOldMddName As String = "SHELL5"
    Private Const DefaultModernOldMddName As String = "SHELL2026"
    Private Const DefaultRepositoryBranch As String = "main"
    Private Const DefaultSuperUser As String = "praneetp"
    Private Const SharedConfigurationBranch As String = "shared-branch"
    Private Const SuperUsersRepositoryPath As String = "superusers.json"
    Private Const RepositoryMappingsRepositoryPath As String = "repositories.json"
    Private Const RepositoryMappingsSyncLockRepositoryPath As String = "repositories-sync-lock.json"
    Private Const RepositoryMappingsSyncLockMaxWaitSeconds As Integer = 120
    Private Const RepositoryMappingsSyncLockRetryDelayMilliseconds As Integer = 2000
    Private Const RepositoryMappingsSyncLockStaleMinutes As Integer = 5
    Private Const RepositoryMappingsSyncLockLocalAbandonedSeconds As Integer = 30
    Private Const UploadLockRepositoryPath As String = "upload-lock.json"
    Private Const UploadLockRetryMinutes As Integer = 5
    Private Const UploadLockStaleMinutes As Integer = 60
    Private Const SharedConfigurationTokenFileName As String = "shared-config-token.txt"
    Private Const RequiredSaveRootFolderName As String = "Mercury Survey Programming"
    Private Const SharedProtectedPrefix As String = "shared:v1:"
    Private Const SharedProtectionPurpose As String = "Mercury Survey Programming shared repository token configuration"

    Public Property DimensionsUrl As String
    Public Property DimensionsUrls As New List(Of String)()
    Public Property RepositoryMappings As New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)
    Public Property SaveLocation As String
    Public Property UpdateChannel As String = "stable"
    Public Property AuthMode As String = "form"
    Public Property UserField As String = "username"
    Public Property PasswordField As String = "password"
    Public Property SuccessContains As String
    Public Property FailureContains As String
    Public Property SaveLoginCredentials As Boolean
    Public Property SavedUsername As String
    Public Property SavedPasswordEncrypted As String
    Public Property SavedCredentialsByUrl As New Dictionary(Of String, SavedLoginCredential)(StringComparer.OrdinalIgnoreCase)
    Public Property SharedConfigurationGithubTokenEncrypted As String
    Public Property SuperUsers As New List(Of String)()
    Public Property ProtectedSuperUsers As New List(Of String)()

    Private Shared ReadOnly SettingsDirectory As String = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Mercury Survey Programming V2")

    Private Shared ReadOnly SettingsPath As String = Path.Combine(SettingsDirectory, "settings.json")
    Private Shared ReadOnly RepositoryMappingsPath As String = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "repositories.json")
    Private Shared ReadOnly SharedConfigurationTokenPath As String = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, SharedConfigurationTokenFileName)
    Private Shared ReadOnly LegacyRepositoryMappingsPath As String = Path.Combine(SettingsDirectory, "repositories.json")
    Private Shared ReadOnly PreviousVersionSettingsPath As String = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Mercury Survey Programming",
        "settings.json")
    Private Shared ReadOnly LegacySettingsPath As String = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DownloadRepoShell",
        "settings.json")

    Public Shared Function GetSettingsPath() As String
        Return SettingsPath
    End Function

    Public Shared Function GetRepositoryMappingsPath() As String
        Return RepositoryMappingsPath
    End Function

    Public Shared Function GetBootstrapTokenPath() As String
        Return SharedConfigurationTokenPath
    End Function

    Public Shared Function Load() As AppSettings
        Dim pathToLoad = SettingsPath
        If Not File.Exists(pathToLoad) AndAlso File.Exists(PreviousVersionSettingsPath) Then
            pathToLoad = PreviousVersionSettingsPath
        End If

        If Not File.Exists(pathToLoad) AndAlso File.Exists(LegacySettingsPath) Then
            pathToLoad = LegacySettingsPath
        End If

        If Not File.Exists(pathToLoad) Then
            Dim empty = New AppSettings()
            empty.RepositoryMappings = LoadRepositoryMappings()
            empty.ApplyDefaults()
            Return empty
        End If

        Try
            Dim values = ReadSettingsFile(pathToLoad)
            Dim loaded = New AppSettings With {
                .DimensionsUrl = GetValue(values, NameOf(DimensionsUrl)),
                .DimensionsUrls = ParseList(GetValue(values, NameOf(DimensionsUrls))),
                .SaveLocation = GetValue(values, NameOf(SaveLocation)),
                .UpdateChannel = GetValue(values, NameOf(UpdateChannel)),
                .AuthMode = GetValue(values, NameOf(AuthMode)),
                .UserField = GetValue(values, NameOf(UserField)),
                .PasswordField = GetValue(values, NameOf(PasswordField)),
                .SuccessContains = GetValue(values, NameOf(SuccessContains)),
                .FailureContains = GetValue(values, NameOf(FailureContains)),
                .SaveLoginCredentials = GetBooleanValue(values, NameOf(SaveLoginCredentials)),
                .SavedUsername = GetValue(values, NameOf(SavedUsername)),
                .SavedPasswordEncrypted = GetValue(values, NameOf(SavedPasswordEncrypted)),
                .SavedCredentialsByUrl = ParseSavedCredentials(GetValue(values, NameOf(SavedCredentialsByUrl))),
                .SharedConfigurationGithubTokenEncrypted = GetValue(values, NameOf(SharedConfigurationGithubTokenEncrypted)),
                .SuperUsers = ParseList(GetValue(values, NameOf(SuperUsers))),
                .ProtectedSuperUsers = ParseList(GetValue(values, NameOf(ProtectedSuperUsers)))
            }
            loaded.RepositoryMappings = LoadRepositoryMappings()
            loaded.ApplyDefaults()
            Return loaded
        Catch
            Dim empty = New AppSettings()
            empty.RepositoryMappings = LoadRepositoryMappings()
            empty.ApplyDefaults()
            Return empty
        End Try
    End Function

    Public Sub Save()
        Directory.CreateDirectory(SettingsDirectory)
        Dim lines = New List(Of String) From {
            CreateLine(NameOf(DimensionsUrl), DimensionsUrl),
            CreateLine(NameOf(DimensionsUrls), String.Join(Environment.NewLine, NormalizeUrls(DimensionsUrls).ToArray())),
            CreateLine(NameOf(SaveLocation), SaveLocation),
            CreateLine(NameOf(UpdateChannel), NormalizeUpdateChannel(UpdateChannel)),
            CreateLine(NameOf(AuthMode), AuthMode),
            CreateLine(NameOf(UserField), UserField),
            CreateLine(NameOf(PasswordField), PasswordField),
            CreateLine(NameOf(SuccessContains), SuccessContains),
            CreateLine(NameOf(FailureContains), FailureContains),
            CreateLine(NameOf(SaveLoginCredentials), SaveLoginCredentials.ToString()),
            CreateLine(NameOf(SavedUsername), SavedUsername),
            CreateLine(NameOf(SavedPasswordEncrypted), SavedPasswordEncrypted),
            CreateLine(NameOf(SavedCredentialsByUrl), SerializeSavedCredentials()),
            CreateLine(NameOf(SharedConfigurationGithubTokenEncrypted), SharedConfigurationGithubTokenEncrypted),
            CreateLine(NameOf(SuperUsers), String.Join(Environment.NewLine, NormalizeSuperUsers(SuperUsers).ToArray())),
            CreateLine(NameOf(ProtectedSuperUsers), String.Join(Environment.NewLine, NormalizeSuperUsers(ProtectedSuperUsers).ToArray()))
        }

        File.WriteAllLines(SettingsPath, lines.ToArray())
        SaveRepositoryMappings()
    End Sub

    Public Function IsOptionsIncomplete() As Boolean
        Return String.IsNullOrWhiteSpace(DimensionsUrl) OrElse NormalizeUrls(DimensionsUrls).Count = 0 OrElse Not IsSaveLocationRootValid(SaveLocation)
    End Function

    Public Shared Function GetRequiredSaveRootName() As String
        Return RequiredSaveRootFolderName
    End Function

    Public Shared Function IsSaveLocationRootValid(saveLocation As String) As Boolean
        If String.IsNullOrWhiteSpace(saveLocation) Then
            Return False
        End If

        Dim cleanedPath = Path.GetFullPath(saveLocation.Trim()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        Return String.Equals(Path.GetFileName(cleanedPath), RequiredSaveRootFolderName, StringComparison.OrdinalIgnoreCase)
    End Function

    Public Function GetProjectSaveLocation() As String
        If Not IsSaveLocationRootValid(SaveLocation) Then
            Throw New AppUserMessageException("Select the output folder named " & RequiredSaveRootFolderName & ".")
        End If

        Dim dimensionsFolder = GetDimensionsFolderName(DimensionsUrl)
        Return Path.Combine(Path.GetFullPath(SaveLocation.Trim()), dimensionsFolder, DateTime.Now.Year.ToString())
    End Function

    Public Shared Function GetDimensionsFolderName(dimensionsUrl As String) As String
        If String.IsNullOrWhiteSpace(dimensionsUrl) Then
            Throw New AppUserMessageException("Dimensions URL is required before the project save folder can be selected.")
        End If

        Dim host = dimensionsUrl.Trim()
        Dim uri As Uri = Nothing
        If Uri.TryCreate(host, UriKind.Absolute, uri) Then
            host = uri.Host
        End If

        Dim match = Regex.Match(host, "dimensions\d+", RegexOptions.IgnoreCase)
        If Not match.Success Then
            Throw New AppUserMessageException("Could not determine the Dimensions folder from URL: " & dimensionsUrl)
        End If

        Return match.Value.ToLowerInvariant()
    End Function

    Public Sub ApplyDefaults()
        If String.IsNullOrWhiteSpace(AuthMode) Then
            AuthMode = "form"
        End If

        If String.IsNullOrWhiteSpace(UserField) Then
            UserField = "username"
        End If

        If String.IsNullOrWhiteSpace(PasswordField) Then
            PasswordField = "password"
        End If

        DimensionsUrl = NormalizeDimensionsLoginUrl(DimensionsUrl)
        DimensionsUrls = NormalizeUrls(DimensionsUrls)
        SavedCredentialsByUrl = NormalizeSavedCredentials(SavedCredentialsByUrl)
        NormalizeRepositoryMappingStorageKeys()
        UpdateChannel = NormalizeUpdateChannel(UpdateChannel)
        SuperUsers = NormalizeSuperUsers(SuperUsers)
        ProtectedSuperUsers = NormalizeSuperUsers(ProtectedSuperUsers)

        If Not SuperUsers.Contains(DefaultSuperUser) Then
            SuperUsers.Insert(0, DefaultSuperUser)
        End If

        If Not ProtectedSuperUsers.Contains(DefaultSuperUser) Then
            ProtectedSuperUsers.Insert(0, DefaultSuperUser)
        End If

        If Not String.IsNullOrWhiteSpace(DimensionsUrl) AndAlso Not DimensionsUrls.Contains(DimensionsUrl) Then
            DimensionsUrls.Insert(0, DimensionsUrl)
        End If

        If RepositoryMappings IsNot Nothing Then
            For Each mappingKey As String In RepositoryMappings.Keys.OrderBy(Function(key) key, StringComparer.OrdinalIgnoreCase).ToList()
                Dim dimensionsUrl = CreateDimensionsUrlFromMappingKey(mappingKey)
                If Not String.IsNullOrWhiteSpace(dimensionsUrl) AndAlso Not DimensionsUrls.Contains(dimensionsUrl) Then
                    DimensionsUrls.Add(dimensionsUrl)
                End If
            Next
        End If

        If String.IsNullOrWhiteSpace(DimensionsUrl) AndAlso DimensionsUrls.Count > 0 Then
            DimensionsUrl = DimensionsUrls(0)
        End If

        If SaveLoginCredentials AndAlso Not String.IsNullOrWhiteSpace(DimensionsUrl) AndAlso
            Not String.IsNullOrWhiteSpace(SavedUsername) AndAlso Not String.IsNullOrWhiteSpace(SavedPasswordEncrypted) AndAlso
            Not SavedCredentialsByUrl.ContainsKey(NormalizeRepositoryMappingKey(DimensionsUrl)) Then
            SavedCredentialsByUrl(NormalizeRepositoryMappingKey(DimensionsUrl)) = New SavedLoginCredential With {
                .Username = SavedUsername,
                .PasswordEncrypted = SavedPasswordEncrypted
            }
        End If

        If RepositoryMappings Is Nothing Then
            RepositoryMappings = New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)
        End If

        If Not RepositoryMappings.ContainsKey(DefaultDimensionsRepositoryHost) Then
            Dim defaultMapping = New RepositoryTemplateMapping()
            defaultMapping.MasterRepositoryUrl = DefaultClassicRepositoryUrl
            RepositoryMappings(DefaultDimensionsRepositoryHost) = defaultMapping
        ElseIf String.IsNullOrWhiteSpace(RepositoryMappings(DefaultDimensionsRepositoryHost).MasterRepositoryUrl) Then
            RepositoryMappings(DefaultDimensionsRepositoryHost).MasterRepositoryUrl = DefaultClassicRepositoryUrl
        End If

    End Sub

    Public Function GetMasterRepositoryUrlForDimensionsUrl(dimensionsUrl As String) As String
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return Nothing
        End If

        Return mapping.GetMasterRepositoryUrl()
    End Function

    Public Sub SetMasterRepositoryUrlForDimensionsUrl(dimensionsUrl As String, repositoryUrl As String)
        Dim normalizedUrl = NormalizeDimensionsLoginUrl(dimensionsUrl)
        Dim cleanedRepositoryUrl = If(repositoryUrl, String.Empty).Trim()
        If String.IsNullOrWhiteSpace(normalizedUrl) Then
            Throw New AppUserMessageException("Select a Dimensions URL.")
        End If

        If String.IsNullOrWhiteSpace(cleanedRepositoryUrl) Then
            Throw New AppUserMessageException("Enter the master GitHub repository URL.")
        End If

        ApplyDefaults()
        AddDimensionsUrl(normalizedUrl)

        Dim mappingKey = GetRepositoryMappingStorageKey(normalizedUrl)
        If RepositoryMappings Is Nothing Then
            RepositoryMappings = New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)
        End If

        Dim mapping = GetRepositoryMappingForDimensionsUrl(normalizedUrl)
        If mapping Is Nothing Then
            RepositoryMappings(mappingKey) = New RepositoryTemplateMapping()
            mapping = RepositoryMappings(mappingKey)
        End If

        mapping.MasterRepositoryUrl = cleanedRepositoryUrl
    End Sub

    Public Function GetRepositoryUrlForDimensionsUrl(dimensionsUrl As String, templateKey As String) As String
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return Nothing
        End If

        Return mapping.GetRepositoryUrl(templateKey)
    End Function

    Public Function GetOldMddNameForDimensionsUrl(dimensionsUrl As String, templateKey As String) As String
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return Nothing
        End If

        Return mapping.GetOldMddName(templateKey)
    End Function

    Public Function GetBranchForDimensionsUrl(dimensionsUrl As String, templateKey As String) As String
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return Nothing
        End If

        Return mapping.GetBranch(templateKey)
    End Function

    Public Function GetGithubTokenForDimensionsUrl(dimensionsUrl As String, templateKey As String) As String
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return Nothing
        End If

        Dim savedToken = mapping.GetGithubToken(templateKey)
        If Not String.IsNullOrWhiteSpace(savedToken) Then
            Return savedToken
        End If

        Return GetGithubAppInstallationToken()
    End Function

    Public Function GetTemplateInfoForDimensionsUrl(dimensionsUrl As String, templateKey As String) As RepositoryTemplateInfo
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return Nothing
        End If

        Dim templateInfo = mapping.GetTemplateInfo(templateKey)
        If templateInfo Is Nothing Then
            Return Nothing
        End If

        Return New RepositoryTemplateInfo With {
            .RepositoryUrl = mapping.GetRepositoryUrl(templateKey),
            .DisplayName = templateInfo.DisplayName,
            .OldMddName = templateInfo.OldMddName,
            .Branch = templateInfo.Branch,
            .GithubToken = mapping.GetGithubToken(templateKey),
            .SortOrder = templateInfo.SortOrder,
            .Visible = templateInfo.Visible
        }
    End Function

    Public Function GetTemplateDisplayNameForDimensionsUrl(dimensionsUrl As String, templateKey As String) As String
        Dim templateInfo = GetTemplateInfoForDimensionsUrl(dimensionsUrl, templateKey)
        If templateInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(templateInfo.DisplayName) Then
            Return templateInfo.DisplayName.Trim()
        End If

        Return FormatTemplateDisplayName(templateKey)
    End Function

    Public Sub SetGithubTokenForDimensionsUrl(dimensionsUrl As String, templateKey As String, githubToken As String)
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Throw New AppUserMessageException("No repository mapping exists for this Dimensions URL.")
        End If

        Dim templateInfo = mapping.GetTemplateInfo(templateKey)
        If templateInfo Is Nothing Then
            Throw New AppUserMessageException("No template mapping exists for this selection.")
        End If

        mapping.SetGithubToken(githubToken)
    End Sub

    Public Function HasMasterRepositoryGithubTokenForDimensionsUrl(dimensionsUrl As String) As Boolean
        If Not String.IsNullOrWhiteSpace(GetMasterRepositoryGithubTokenForDimensionsUrl(dimensionsUrl)) Then
            Return True
        End If

        For Each githubToken As String In GetSharedConfigurationWriteTokenCandidates(String.Empty)
            If Not String.IsNullOrWhiteSpace(githubToken) Then
                Return True
            End If
        Next

        Return False
    End Function

    Public Function GetMasterRepositoryGithubTokenForDimensionsUrl(dimensionsUrl As String) As String
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return String.Empty
        End If

        Return mapping.GetGithubToken(String.Empty)
    End Function

    Public Sub SetMasterRepositoryGithubTokenForDimensionsUrl(dimensionsUrl As String, githubToken As String)
        Dim normalizedUrl = NormalizeDimensionsLoginUrl(dimensionsUrl)
        Dim cleanedGithubToken = If(githubToken, String.Empty).Trim()

        If String.IsNullOrWhiteSpace(normalizedUrl) Then
            Throw New AppUserMessageException("Select a Dimensions URL.")
        End If

        If String.IsNullOrWhiteSpace(cleanedGithubToken) Then
            Throw New AppUserMessageException("Paste the master GitHub token.")
        End If

        ApplyDefaults()
        AddDimensionsUrl(normalizedUrl)

        Dim mappingKey = GetRepositoryMappingStorageKey(normalizedUrl)
        If RepositoryMappings Is Nothing Then
            RepositoryMappings = New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)
        End If

        Dim mapping = GetRepositoryMappingForDimensionsUrl(normalizedUrl)
        If mapping Is Nothing Then
            If Not RepositoryMappings.ContainsKey(mappingKey) Then
                RepositoryMappings(mappingKey) = New RepositoryTemplateMapping()
            End If

            mapping = RepositoryMappings(mappingKey)
        End If

        mapping.SetGithubToken(cleanedGithubToken)
    End Sub

    Public Sub SetTemplateForDimensionsUrl(dimensionsUrl As String, templateKey As String, repositoryUrl As String, oldMddName As String, branch As String, githubToken As String, keepExistingTokenWhenBlank As Boolean, Optional visible As Boolean = True, Optional displayName As String = Nothing, Optional sortOrder As Integer = -1)
        Dim normalizedUrl = NormalizeDimensionsLoginUrl(dimensionsUrl)
        Dim cleanedTemplateKey = NormalizeTemplateKey(templateKey)
        Dim cleanedRepositoryUrl = If(repositoryUrl, String.Empty).Trim()
        Dim cleanedGithubToken = If(githubToken, String.Empty).Trim()

        If String.IsNullOrWhiteSpace(normalizedUrl) Then
            Throw New AppUserMessageException("Select a Dimensions URL.")
        End If

        If String.IsNullOrWhiteSpace(cleanedTemplateKey) Then
            Throw New AppUserMessageException("Enter a template name.")
        End If

        If String.IsNullOrWhiteSpace(cleanedRepositoryUrl) Then
            Throw New AppUserMessageException("Enter the master GitHub repository URL.")
        End If

        ApplyDefaults()
        AddDimensionsUrl(normalizedUrl)

        Dim mappingKey = GetRepositoryMappingStorageKey(normalizedUrl)
        If RepositoryMappings Is Nothing Then
            RepositoryMappings = New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)
        End If

        Dim mapping = GetRepositoryMappingForDimensionsUrl(normalizedUrl)
        If mapping Is Nothing Then
            If Not RepositoryMappings.ContainsKey(mappingKey) Then
                RepositoryMappings(mappingKey) = New RepositoryTemplateMapping()
            End If

            mapping = RepositoryMappings(mappingKey)
        End If

        If keepExistingTokenWhenBlank AndAlso String.IsNullOrWhiteSpace(cleanedGithubToken) Then
            cleanedGithubToken = mapping.GetGithubToken(cleanedTemplateKey)
        End If

        mapping.MasterRepositoryUrl = cleanedRepositoryUrl
        mapping.SetTemplateInfo(cleanedTemplateKey, cleanedRepositoryUrl, If(oldMddName, String.Empty), If(branch, String.Empty), cleanedGithubToken, visible, displayName, sortOrder)
    End Sub

    Public Sub RemoveTemplateForDimensionsUrl(dimensionsUrl As String, templateKey As String)
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Throw New AppUserMessageException("No repository mapping exists for this Dimensions URL.")
        End If

        Dim cleanedTemplateKey = NormalizeTemplateKey(templateKey)
        If String.IsNullOrWhiteSpace(cleanedTemplateKey) Then
            Throw New AppUserMessageException("Select a template to delete.")
        End If

        mapping.RemoveTemplate(cleanedTemplateKey)
    End Sub
    Public Function MoveTemplateForDimensionsUrl(dimensionsUrl As String, templateKey As String, moveOffset As Integer) As Boolean
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Throw New AppUserMessageException("No repository mapping exists for this Dimensions URL.")
        End If

        Dim cleanedTemplateKey = NormalizeTemplateKey(templateKey)
        If String.IsNullOrWhiteSpace(cleanedTemplateKey) OrElse moveOffset = 0 Then
            Return False
        End If

        Dim templateKeys = FilterTemplateKeys(mapping.GetTemplateKeys())
        Dim currentIndex = templateKeys.FindIndex(Function(key) String.Equals(key, cleanedTemplateKey, StringComparison.OrdinalIgnoreCase))
        If currentIndex < 0 Then
            Return False
        End If

        Dim newIndex = Math.Max(0, Math.Min(templateKeys.Count - 1, currentIndex + moveOffset))
        If newIndex = currentIndex Then
            Return False
        End If

        Dim selectedKey = templateKeys(currentIndex)
        templateKeys.RemoveAt(currentIndex)
        templateKeys.Insert(newIndex, selectedKey)
        mapping.SetTemplateOrder(templateKeys)
        Return True
    End Function

    Public Sub SetSharedConfigurationGithubToken(githubToken As String)
        SharedConfigurationGithubTokenEncrypted = ProtectValue(If(githubToken, String.Empty).Trim())
    End Sub

    Public Function GetSharedConfigurationGithubToken() As String
        Return UnprotectValue(SharedConfigurationGithubTokenEncrypted)
    End Function

    Public Function GetSharedConfigurationRepositoryUrl() As String
        If RepositoryMappings IsNot Nothing Then
            For Each mappingKey As String In RepositoryMappings.Keys.OrderBy(Function(key) key, StringComparer.OrdinalIgnoreCase)
                Dim mapping = RepositoryMappings(mappingKey)
                If mapping IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(mapping.GetMasterRepositoryUrl()) Then
                    Return mapping.GetMasterRepositoryUrl()
                End If
            Next
        End If

        Return DefaultClassicRepositoryUrl
    End Function

    Public Function GetSharedConfigurationBranch() As String
        Return SharedConfigurationBranch
    End Function

    Public Function GetSharedConfigurationReadToken() As String
        Return GetSharedConfigurationToken()
    End Function

    Public Function IsSuperUser(username As String) As Boolean
        Dim cleanedUsername = NormalizeSuperUserName(username)
        If String.IsNullOrWhiteSpace(cleanedUsername) Then
            Return False
        End If

        ApplyDefaults()
        Return SuperUsers.Contains(cleanedUsername)
    End Function

    Public Shared Function NormalizeUpdateChannel(value As String) As String
        Dim cleaned = If(value, String.Empty).Trim().ToLowerInvariant()
        If String.Equals(cleaned, "test", StringComparison.OrdinalIgnoreCase) Then
            Return "test"
        End If

        Return "stable"
    End Function

    Public Function GetUpdateChannelDisplayName() As String
        If String.Equals(NormalizeUpdateChannel(UpdateChannel), "test", StringComparison.OrdinalIgnoreCase) Then
            Return "Test"
        End If

        Return "Stable"
    End Function

    Public Function IsProtectedSuperUser(username As String) As Boolean
        ApplyDefaults()
        Dim cleanedUsername = NormalizeSuperUserName(username)
        Return ProtectedSuperUsers.Any(Function(protectedUser) String.Equals(protectedUser, cleanedUsername, StringComparison.OrdinalIgnoreCase))
    End Function
    Public Sub AddSuperUser(username As String)
        Dim cleanedUsername = NormalizeSuperUserName(username)
        If String.IsNullOrWhiteSpace(cleanedUsername) Then
            Throw New ArgumentException("Enter a superuser login name.")
        End If

        ApplyDefaults()
        If Not SuperUsers.Contains(cleanedUsername) Then
            SuperUsers.Add(cleanedUsername)
        End If
    End Sub

    Public Sub RemoveSuperUser(username As String)
        Dim cleanedUsername = NormalizeSuperUserName(username)
        If IsProtectedSuperUser(cleanedUsername) Then
            Throw New AppUserMessageException(cleanedUsername & " is protected and cannot be removed.")
        End If

        ApplyDefaults()
        SuperUsers.Remove(cleanedUsername)
    End Sub

    Public Async Function SyncSuperUsersFromGithubAsync() As Task(Of Boolean)
        Dim json = Await DownloadSharedTextFileWithFallbackAsync(SuperUsersRepositoryPath)
        If String.IsNullOrWhiteSpace(json) Then
            Return False
        End If

        Dim downloadedUsers = ParseJsonStringArray(json)
        If downloadedUsers.Count = 0 Then
            Return False
        End If

        SuperUsers = NormalizeSuperUsers(downloadedUsers)
        ApplyDefaults()
        Save()
        Return True
    End Function

    Public Async Function SyncRepositoryMappingsFromGithubAsync() As Task(Of Boolean)
        Dim json = Await DownloadSharedTextFileWithFallbackAsync(RepositoryMappingsRepositoryPath)
        If String.IsNullOrWhiteSpace(json) Then
            Return False
        End If

        Dim downloadedMappings = ParseRepositoryMappingsJson(json)
        ResetLegacyV1RepositoryMappingsForV2(downloadedMappings)
        If downloadedMappings.Count = 0 Then
            Return False
        End If

        PreserveLocalRepositoryTemplateMetadata(downloadedMappings)
        PreserveLocalGithubTokens(downloadedMappings)
        RepositoryMappings = downloadedMappings
        ApplyDefaults()
        SaveRepositoryMappings()

        Return True
    End Function

    Public Async Function UploadRepositoryMappingsToGithubAsync(templateKey As String) As Task
        Await RunRepositoryMappingsSyncWithLockAsync(templateKey, Function() UploadRepositoryMappingsToGithubUnlockedAsync(templateKey))
    End Function

    Private Async Function UploadRepositoryMappingsToGithubUnlockedAsync(templateKey As String) As Task
        ApplyDefaults()
        SaveRepositoryMappings()

        Dim pendingMappings = ParseRepositoryMappingsJson(SerializeRepositoryMappingsJson())
        Dim remoteJson = Await DownloadSharedTextFileWithFallbackAsync(RepositoryMappingsRepositoryPath)
        If Not String.IsNullOrWhiteSpace(remoteJson) Then
            Dim remoteMappings = ParseRepositoryMappingsJson(remoteJson)
            ResetLegacyV1RepositoryMappingsForV2(remoteMappings)
            If remoteMappings.Count > 0 Then
                MergePendingRepositoryMappingsIntoRemote(pendingMappings, remoteMappings, templateKey)
                RepositoryMappings = remoteMappings
                ApplyDefaults()
                SaveRepositoryMappings()
            End If
        End If

        Await EnsureTemplateBranchesExistOnGithubAsync()

        Await UploadSharedTextFileWithFallbackAsync(
            templateKey,
            RepositoryMappingsRepositoryPath,
            SerializeRepositoryMappingsJson(),
            "Update master repository shared-branch configuration",
            "GitHub could not upload repositories.json.")
    End Function

    Private Async Function RunRepositoryMappingsSyncWithLockAsync(templateKey As String, work As Func(Of Task)) As Task
        Dim lockId = Guid.NewGuid().ToString("N")
        Dim deadlineUtc = DateTime.UtcNow.AddSeconds(RepositoryMappingsSyncLockMaxWaitSeconds)
        Dim lockAcquired = False

        Do
            Dim existingLockJson As String = Nothing
            Try
                existingLockJson = Await DownloadSharedTextFileWithFallbackAsync(RepositoryMappingsSyncLockRepositoryPath)
            Catch ex As Exception
                AppLogger.Error("Could not read repository mappings sync lock.", ex)
            End Try

            If IsRepositoryMappingsSyncLockOwner(existingLockJson, lockId) Then
                lockAcquired = True
                Exit Do
            End If

            If Not String.IsNullOrWhiteSpace(existingLockJson) AndAlso
                Not IsRepositoryMappingsSyncLockStale(existingLockJson) AndAlso
                Not IsRepositoryMappingsSyncLockAbandonedOnThisMachine(existingLockJson) Then
                If DateTime.UtcNow >= deadlineUtc Then
                    Throw New AppUserMessageException("Another sync started but did not finish. Please wait a moment and try again. If this keeps happening, close and reopen the app.")
                End If

                Await Task.Delay(RepositoryMappingsSyncLockRetryDelayMilliseconds)
                Continue Do
            End If

            If Not String.IsNullOrWhiteSpace(existingLockJson) Then
                Try
                    Await DeleteSharedTextFileWithFallbackAsync(templateKey, RepositoryMappingsSyncLockRepositoryPath, "Remove stale repository mappings sync lock")
                    AppLogger.Info("Removed stale repository mappings sync lock.")
                Catch ex As Exception
                    AppLogger.Error("Could not remove stale repository mappings sync lock.", ex)
                End Try
            End If

            Try
                Await UploadSharedTextFileWithFallbackAsync(
                    templateKey,
                    RepositoryMappingsSyncLockRepositoryPath,
                    BuildRepositoryMappingsSyncLockJson(lockId),
                    "Create repository mappings sync lock",
                    "GitHub could not create the template configuration sync lock.")

                Dim confirmedLockJson = Await DownloadSharedTextFileWithFallbackAsync(RepositoryMappingsSyncLockRepositoryPath)
                If IsRepositoryMappingsSyncLockOwner(confirmedLockJson, lockId) Then
                    lockAcquired = True
                    Exit Do
                End If
            Catch ex As Exception When Not IsGithubAuthenticationFailure(ex)
                AppLogger.Info("Repository mappings sync lock is currently busy. Waiting before retry.")
            End Try

            If DateTime.UtcNow >= deadlineUtc Then
                Throw New AppUserMessageException("Another sync started but did not finish. Please wait a moment and try again. If this keeps happening, close and reopen the app.")
            End If

            Await Task.Delay(RepositoryMappingsSyncLockRetryDelayMilliseconds)
        Loop

        Dim workException As Exception = Nothing
        Try
            Await work()
        Catch ex As Exception
            workException = ex
        End Try

        If lockAcquired Then
            Try
                Await DeleteSharedTextFileWithFallbackAsync(templateKey, RepositoryMappingsSyncLockRepositoryPath, "Remove repository mappings sync lock")
            Catch ex As Exception
                AppLogger.Error("Could not remove repository mappings sync lock.", ex)
            End Try
        End If

        If workException IsNot Nothing Then
            Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(workException).Throw()
        End If
    End Function

    Private Function BuildRepositoryMappingsSyncLockJson(lockId As String) As String
        Dim lines = New List(Of String) From {
            "{",
            "  ""id"": """ & EscapeJsonString(lockId) & """,",
            "  ""createdUtc"": """ & EscapeJsonString(DateTime.UtcNow.ToString("o")) & """,",
            "  ""machine"": """ & EscapeJsonString(Environment.MachineName) & """,",
            "  ""processId"": """ & EscapeJsonString(System.Diagnostics.Process.GetCurrentProcess().Id.ToString(Globalization.CultureInfo.InvariantCulture)) & """",
            "}"
        }

        Return String.Join(Environment.NewLine, lines.ToArray())
    End Function

    Private Shared Function IsRepositoryMappingsSyncLockOwner(lockJson As String, lockId As String) As Boolean
        If String.IsNullOrWhiteSpace(lockJson) OrElse String.IsNullOrWhiteSpace(lockId) Then
            Return False
        End If

        Dim properties = ParseJsonObjectProperties(lockJson)
        Return String.Equals(GetJsonPropertyString(properties, "id"), lockId, StringComparison.Ordinal)
    End Function

    Private Shared Function IsRepositoryMappingsSyncLockAbandonedOnThisMachine(lockJson As String) As Boolean
        If String.IsNullOrWhiteSpace(lockJson) Then
            Return False
        End If

        Dim properties = ParseJsonObjectProperties(lockJson)
        If Not String.Equals(GetJsonPropertyString(properties, "machine"), Environment.MachineName, StringComparison.OrdinalIgnoreCase) Then
            Return False
        End If

        Dim processIdText = GetJsonPropertyString(properties, "processId")
        Dim processId As Integer
        If Integer.TryParse(processIdText, processId) Then
            Try
                Dim process = System.Diagnostics.Process.GetProcessById(processId)
                Return process.HasExited
            Catch
                Return True
            End Try
        End If

        Dim createdUtc = ParseUtcDate(GetJsonPropertyString(properties, "createdUtc"))
        If Not createdUtc.HasValue Then
            Return True
        End If

        Return DateTime.UtcNow.Subtract(createdUtc.Value).TotalSeconds > RepositoryMappingsSyncLockLocalAbandonedSeconds
    End Function
    Private Shared Function IsRepositoryMappingsSyncLockStale(lockJson As String) As Boolean
        If String.IsNullOrWhiteSpace(lockJson) Then
            Return False
        End If

        Dim properties = ParseJsonObjectProperties(lockJson)
        Dim createdUtc = ParseUtcDate(GetJsonPropertyString(properties, "createdUtc"))
        If Not createdUtc.HasValue Then
            Return True
        End If

        Return DateTime.UtcNow.Subtract(createdUtc.Value).TotalMinutes > RepositoryMappingsSyncLockStaleMinutes
    End Function

    Private Async Function EnsureTemplateBranchesExistOnGithubAsync() As Task
        If RepositoryMappings Is Nothing Then
            Return
        End If

        For Each mappingEntry In RepositoryMappings
            Dim mapping = mappingEntry.Value
            If mapping Is Nothing Then
                Continue For
            End If

            Dim repositoryUrl = mapping.GetMasterRepositoryUrl()
            If String.IsNullOrWhiteSpace(repositoryUrl) Then
                Continue For
            End If

            For Each templateKey As String In mapping.GetTemplateKeys()
                If IsReservedTemplateBranch(templateKey) Then
                    Continue For
                End If

                Dim templateInfo = mapping.GetTemplateInfo(templateKey)
                If templateInfo Is Nothing Then
                    Continue For
                End If

                Dim branch = If(templateInfo.Branch, String.Empty).Trim()
                If String.IsNullOrWhiteSpace(branch) Then
                    branch = templateKey
                End If

                If IsReservedTemplateBranch(branch) Then
                    Continue For
                End If

                Dim branchReady As Boolean = False
                Dim lastException As Exception = Nothing

                For Each githubToken As String In GetSharedConfigurationWriteTokenCandidates(templateKey)
                    If String.IsNullOrWhiteSpace(githubToken) Then
                        Continue For
                    End If

                    Try
                        Await GithubRepositoryUploader.EnsureBranchExistsAsync(repositoryUrl, branch, Nothing, githubToken)
                        branchReady = True
                        Exit For
                    Catch ex As Exception When IsGithubAuthenticationFailure(ex)
                        lastException = ex
                        AppLogger.Info("Template branch creation credential failed for '" & branch & "'. Trying next credential.")
                    Catch ex As Exception
                        lastException = ex
                        Exit For
                    End Try
                Next

                If Not branchReady Then
                    If lastException IsNot Nothing Then
                        Throw lastException
                    End If

                    Throw New AppUserMessageException("GitHub could not create template branch '" & branch & "'. No GitHub write credential is available.")
                End If

                AppLogger.Info("Template branch is available in GitHub: " & branch)
            Next
        Next
    End Function
    Public Async Function MergeTemplateBranchesFromGithubAsync(dimensionsUrl As String) As Task(Of Integer)
        ApplyDefaults()
        Return Await MergeTemplateBranchesForDimensionsUrlAsync(NormalizeDimensionsLoginUrl(dimensionsUrl))
    End Function

    Public Async Function MergeAllTemplateBranchesFromGithubAsync() As Task(Of Integer)
        ApplyDefaults()

        Dim totalAdded As Integer = 0
        Dim urls = NormalizeUrls(DimensionsUrls)
        If urls.Count = 0 AndAlso RepositoryMappings IsNot Nothing Then
            For Each mappingKey As String In RepositoryMappings.Keys.OrderBy(Function(key) key, StringComparer.OrdinalIgnoreCase)
                Dim dimensionsUrl = CreateDimensionsUrlFromMappingKey(mappingKey)
                If Not String.IsNullOrWhiteSpace(dimensionsUrl) AndAlso Not urls.Contains(dimensionsUrl) Then
                    urls.Add(dimensionsUrl)
                End If
            Next
        End If

        For Each dimensionsUrl As String In urls
            totalAdded += Await MergeTemplateBranchesForDimensionsUrlAsync(dimensionsUrl)
        Next

        Return totalAdded
    End Function

    Private Async Function MergeTemplateBranchesForDimensionsUrlAsync(dimensionsUrl As String) As Task(Of Integer)
        Dim normalizedUrl = NormalizeDimensionsLoginUrl(dimensionsUrl)
        Dim mapping = GetRepositoryMappingForDimensionsUrl(normalizedUrl)
        If mapping Is Nothing Then
            AppLogger.Info("Template branch import skipped because no repository mapping exists for: " & If(normalizedUrl, String.Empty))
            Return 0
        End If

        Dim repositoryUrl = mapping.GetMasterRepositoryUrl()
        If String.IsNullOrWhiteSpace(repositoryUrl) Then
            AppLogger.Info("Template branch import skipped because no master repository URL exists for: " & If(normalizedUrl, String.Empty))
            Return 0
        End If

        Dim branches As List(Of String) = Nothing
        Dim lastAuthException As Exception = Nothing

        For Each githubToken As String In GetMasterRepositoryBranchReadTokenCandidates()
            Try
                branches = Await GithubRepositoryUploader.ListBranchesAsync(repositoryUrl, githubToken)
                Exit For
            Catch ex As Exception When IsGithubBranchListRetryableFailure(ex)
                lastAuthException = ex
                AppLogger.Info("Master repository branch-list credential failed for " & repositoryUrl & ". Trying next credential.")
            End Try
        Next

        If branches Is Nothing Then
            If lastAuthException IsNot Nothing Then
                Throw lastAuthException
            End If

            branches = New List(Of String)()
        End If

        AppLogger.Info("GitHub branch import found " & branches.Count.ToString(Globalization.CultureInfo.InvariantCulture) & " branch(es) in " & repositoryUrl & ".")

        Dim addedCount As Integer = 0
        For Each branchName As String In branches
            Dim cleanedBranch = If(branchName, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(cleanedBranch) OrElse IsReservedTemplateBranch(cleanedBranch) Then
                Continue For
            End If

            Dim templateKey = NormalizeTemplateKey(cleanedBranch)
            If String.IsNullOrWhiteSpace(templateKey) OrElse mapping.GetTemplateInfo(templateKey) IsNot Nothing OrElse mapping.IsTemplateDeleted(templateKey) Then
                Continue For
            End If

            mapping.SetTemplateInfo(templateKey, repositoryUrl, String.Empty, cleanedBranch, String.Empty, True, FormatTemplateDisplayName(cleanedBranch))
            addedCount += 1
        Next

        If addedCount > 0 Then
            SaveRepositoryMappings()
            AppLogger.Info("Imported " & addedCount.ToString(Globalization.CultureInfo.InvariantCulture) & " template branch(es) from GitHub for " & If(normalizedUrl, String.Empty) & ".")
        End If

        Return addedCount
    End Function
    Public Function GetRepositoryMappingsSyncText() As String
        ApplyDefaults()
        Return SerializeRepositoryMappingsJson()
    End Function

    Private Sub NormalizeRepositoryMappingStorageKeys()
        If RepositoryMappings Is Nothing Then
            RepositoryMappings = New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)
            Return
        End If

        Dim normalizedMappings = New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)
        For Each mappingEntry In RepositoryMappings.ToList()
            Dim storageKey = GetRepositoryMappingStorageKey(mappingEntry.Key)
            If String.IsNullOrWhiteSpace(storageKey) Then
                Continue For
            End If

            If Not normalizedMappings.ContainsKey(storageKey) Then
                normalizedMappings(storageKey) = New RepositoryTemplateMapping()
            End If

            Dim targetMapping = normalizedMappings(storageKey)
            If mappingEntry.Value Is Nothing Then
                Continue For
            End If

            If String.IsNullOrWhiteSpace(targetMapping.MasterRepositoryUrl) Then
                targetMapping.MasterRepositoryUrl = mappingEntry.Value.GetMasterRepositoryUrl()
            End If

            If String.IsNullOrWhiteSpace(targetMapping.GetGithubToken(String.Empty)) AndAlso Not String.IsNullOrWhiteSpace(mappingEntry.Value.GetGithubToken(String.Empty)) Then
                targetMapping.SetGithubToken(mappingEntry.Value.GetGithubToken(String.Empty))
            End If

            For Each deletedTemplateKey As String In mappingEntry.Value.GetDeletedTemplateKeys()
                targetMapping.MarkTemplateDeleted(deletedTemplateKey)
            Next

            For Each templateKey As String In mappingEntry.Value.GetTemplateKeys()
                If targetMapping.GetTemplateInfo(templateKey) IsNot Nothing Then
                    Continue For
                End If

                Dim templateInfo = mappingEntry.Value.GetTemplateInfo(templateKey)
                If templateInfo IsNot Nothing Then
                    targetMapping.SetTemplateInfo(templateKey, templateInfo.RepositoryUrl, templateInfo.OldMddName, templateInfo.Branch, templateInfo.GithubToken, templateInfo.Visible, templateInfo.DisplayName, templateInfo.SortOrder)
                End If
            Next
        Next

        RepositoryMappings = normalizedMappings
    End Sub

    Private Sub MergePendingRepositoryMappingsIntoRemote(pendingMappings As Dictionary(Of String, RepositoryTemplateMapping), remoteMappings As Dictionary(Of String, RepositoryTemplateMapping), changedTemplateKey As String)
        If pendingMappings Is Nothing OrElse remoteMappings Is Nothing Then
            Return
        End If

        Dim normalizedChangedTemplateKey = NormalizeTemplateKey(changedTemplateKey)

        For Each pendingEntry In pendingMappings
            If pendingEntry.Value Is Nothing Then
                Continue For
            End If

            Dim mappingKey = GetRepositoryMappingStorageKey(pendingEntry.Key)
            If String.IsNullOrWhiteSpace(mappingKey) Then
                Continue For
            End If

            If Not remoteMappings.ContainsKey(mappingKey) OrElse remoteMappings(mappingKey) Is Nothing Then
                remoteMappings(mappingKey) = New RepositoryTemplateMapping()
            End If

            Dim remoteMapping = remoteMappings(mappingKey)
            Dim pendingMapping = pendingEntry.Value
            If Not String.IsNullOrWhiteSpace(pendingMapping.GetMasterRepositoryUrl()) Then
                remoteMapping.MasterRepositoryUrl = pendingMapping.GetMasterRepositoryUrl()
            End If

            If Not String.IsNullOrWhiteSpace(pendingMapping.GetGithubToken(String.Empty)) Then
                remoteMapping.SetGithubToken(pendingMapping.GetGithubToken(String.Empty))
            End If

            For Each deletedTemplateKey As String In pendingMapping.GetDeletedTemplateKeys()
                remoteMapping.MarkTemplateDeleted(deletedTemplateKey)
            Next

            For Each pendingTemplateKey As String In pendingMapping.GetTemplateKeys()
                If IsReservedTemplateBranch(pendingTemplateKey) Then
                    Continue For
                End If

                Dim pendingInfo = pendingMapping.GetTemplateInfo(pendingTemplateKey)
                If pendingInfo Is Nothing Then
                    Continue For
                End If

                Dim remoteInfo = remoteMapping.GetTemplateInfo(pendingTemplateKey)
                If remoteInfo Is Nothing Then
                    remoteMapping.SetTemplateInfo(pendingTemplateKey, pendingInfo.RepositoryUrl, pendingInfo.OldMddName, pendingInfo.Branch, pendingInfo.GithubToken, pendingInfo.Visible, pendingInfo.DisplayName, pendingInfo.SortOrder)
                    Continue For
                End If

                Dim pendingTemplateIsChanged = String.Equals(NormalizeTemplateKey(pendingTemplateKey), normalizedChangedTemplateKey, StringComparison.OrdinalIgnoreCase)
                Dim displayName As String
                Dim oldMddName As String
                Dim branch As String
                Dim repositoryUrl As String
                Dim githubToken As String
                Dim visible As Boolean
                Dim sortOrder As Integer

                If pendingTemplateIsChanged Then
                    Dim pendingDisplayNameIsReal = Not String.IsNullOrWhiteSpace(pendingInfo.DisplayName) AndAlso Not IsFallbackTemplateDisplayName(pendingTemplateKey, pendingInfo.DisplayName)
                    Dim remoteDisplayNameIsReal = Not String.IsNullOrWhiteSpace(remoteInfo.DisplayName) AndAlso Not IsFallbackTemplateDisplayName(pendingTemplateKey, remoteInfo.DisplayName)
                    If pendingDisplayNameIsReal OrElse Not remoteDisplayNameIsReal Then
                        displayName = If(Not String.IsNullOrWhiteSpace(pendingInfo.DisplayName), pendingInfo.DisplayName, remoteInfo.DisplayName)
                    Else
                        displayName = remoteInfo.DisplayName
                    End If
                    oldMddName = If(Not String.IsNullOrWhiteSpace(pendingInfo.OldMddName), pendingInfo.OldMddName, remoteInfo.OldMddName)
                    branch = If(Not String.IsNullOrWhiteSpace(pendingInfo.Branch), pendingInfo.Branch, remoteInfo.Branch)
                    repositoryUrl = If(Not String.IsNullOrWhiteSpace(pendingInfo.RepositoryUrl), pendingInfo.RepositoryUrl, remoteInfo.RepositoryUrl)
                    githubToken = If(Not String.IsNullOrWhiteSpace(pendingInfo.GithubToken), pendingInfo.GithubToken, remoteInfo.GithubToken)
                    visible = pendingInfo.Visible
                    sortOrder = If(pendingInfo.SortOrder > 0, pendingInfo.SortOrder, remoteInfo.SortOrder)
                Else
                    Dim pendingDisplayNameIsReal = Not String.IsNullOrWhiteSpace(pendingInfo.DisplayName) AndAlso Not IsFallbackTemplateDisplayName(pendingTemplateKey, pendingInfo.DisplayName)
                    Dim remoteDisplayNameIsReal = Not String.IsNullOrWhiteSpace(remoteInfo.DisplayName) AndAlso Not IsFallbackTemplateDisplayName(pendingTemplateKey, remoteInfo.DisplayName)
                    If remoteDisplayNameIsReal Then
                        displayName = remoteInfo.DisplayName
                    ElseIf pendingDisplayNameIsReal Then
                        displayName = pendingInfo.DisplayName
                    Else
                        displayName = If(Not String.IsNullOrWhiteSpace(remoteInfo.DisplayName), remoteInfo.DisplayName, pendingInfo.DisplayName)
                    End If
                    oldMddName = If(Not String.IsNullOrWhiteSpace(remoteInfo.OldMddName), remoteInfo.OldMddName, pendingInfo.OldMddName)
                    branch = If(Not String.IsNullOrWhiteSpace(remoteInfo.Branch), remoteInfo.Branch, pendingInfo.Branch)
                    repositoryUrl = If(Not String.IsNullOrWhiteSpace(remoteInfo.RepositoryUrl), remoteInfo.RepositoryUrl, pendingInfo.RepositoryUrl)
                    githubToken = If(Not String.IsNullOrWhiteSpace(remoteInfo.GithubToken), remoteInfo.GithubToken, pendingInfo.GithubToken)
                    visible = remoteInfo.Visible
                    sortOrder = If(pendingInfo.SortOrder > 0, pendingInfo.SortOrder, remoteInfo.SortOrder)
                End If
                remoteMapping.SetTemplateInfo(pendingTemplateKey, repositoryUrl, oldMddName, branch, githubToken, visible, displayName, sortOrder)
            Next
        Next
    End Sub
    Private Sub PreserveLocalRepositoryTemplateMetadata(downloadedMappings As Dictionary(Of String, RepositoryTemplateMapping))
        If downloadedMappings Is Nothing OrElse RepositoryMappings Is Nothing Then
            Return
        End If

        For Each localEntry In RepositoryMappings
            If localEntry.Value Is Nothing Then
                Continue For
            End If

            Dim downloadedMapping As RepositoryTemplateMapping = Nothing
            Dim localMappingKey = GetRepositoryMappingKeyForDimensionsUrl(localEntry.Key)
            If Not String.IsNullOrWhiteSpace(localMappingKey) AndAlso downloadedMappings.ContainsKey(localMappingKey) Then
                downloadedMapping = downloadedMappings(localMappingKey)
            ElseIf downloadedMappings.ContainsKey(localEntry.Key) Then
                downloadedMapping = downloadedMappings(localEntry.Key)
            End If

            If downloadedMapping Is Nothing Then
                Continue For
            End If

For Each templateKey As String In localEntry.Value.GetTemplateKeys()
                If IsReservedTemplateBranch(templateKey) Then
                    Continue For
                End If

                Dim localInfo = localEntry.Value.GetTemplateInfo(templateKey)
                If localInfo Is Nothing Then
                    Continue For
                End If

                Dim downloadedInfo = downloadedMapping.GetTemplateInfo(templateKey)
                If downloadedInfo Is Nothing Then
                    Continue For
                End If

                Dim localDisplayNameIsReal = Not String.IsNullOrWhiteSpace(localInfo.DisplayName) AndAlso Not IsFallbackTemplateDisplayName(templateKey, localInfo.DisplayName)
                Dim downloadedDisplayNameIsReal = Not String.IsNullOrWhiteSpace(downloadedInfo.DisplayName) AndAlso Not IsFallbackTemplateDisplayName(templateKey, downloadedInfo.DisplayName)
                Dim displayName As String
                If downloadedDisplayNameIsReal Then
                    displayName = downloadedInfo.DisplayName
                ElseIf localDisplayNameIsReal Then
                    displayName = localInfo.DisplayName
                Else
                    displayName = If(Not String.IsNullOrWhiteSpace(downloadedInfo.DisplayName), downloadedInfo.DisplayName, localInfo.DisplayName)
                End If
                Dim oldMddName = If(Not String.IsNullOrWhiteSpace(downloadedInfo.OldMddName), downloadedInfo.OldMddName, localInfo.OldMddName)
                Dim branch = If(Not String.IsNullOrWhiteSpace(downloadedInfo.Branch), downloadedInfo.Branch, localInfo.Branch)
                Dim repositoryUrl = If(Not String.IsNullOrWhiteSpace(downloadedInfo.RepositoryUrl), downloadedInfo.RepositoryUrl, localInfo.RepositoryUrl)
                Dim githubToken = If(Not String.IsNullOrWhiteSpace(downloadedInfo.GithubToken), downloadedInfo.GithubToken, localInfo.GithubToken)

                If Not String.Equals(If(downloadedInfo.DisplayName, String.Empty), If(displayName, String.Empty), StringComparison.Ordinal) OrElse
                    Not String.Equals(If(downloadedInfo.OldMddName, String.Empty), If(oldMddName, String.Empty), StringComparison.Ordinal) OrElse
                    Not String.Equals(If(downloadedInfo.Branch, String.Empty), If(branch, String.Empty), StringComparison.Ordinal) Then
                    downloadedMapping.SetTemplateInfo(templateKey, repositoryUrl, oldMddName, branch, githubToken, downloadedInfo.Visible, displayName, downloadedInfo.SortOrder)
                    AppLogger.Info("Preserved local template metadata fields during shared configuration sync: " & templateKey)
                End If
            Next
        Next
    End Sub
    Private Sub PreserveLocalGithubTokens(downloadedMappings As Dictionary(Of String, RepositoryTemplateMapping))
        If downloadedMappings Is Nothing OrElse RepositoryMappings Is Nothing Then
            Return
        End If

        For Each downloadedEntry In downloadedMappings
            If downloadedEntry.Value Is Nothing Then
                Continue For
            End If

            Dim localMapping As RepositoryTemplateMapping = Nothing
            Dim localMappingKey = GetRepositoryMappingKeyForDimensionsUrl(downloadedEntry.Key)
            If Not String.IsNullOrWhiteSpace(localMappingKey) AndAlso RepositoryMappings.ContainsKey(localMappingKey) Then
                localMapping = RepositoryMappings(localMappingKey)
            ElseIf RepositoryMappings.ContainsKey(downloadedEntry.Key) Then
                localMapping = RepositoryMappings(downloadedEntry.Key)
            End If

            If localMapping Is Nothing Then
                Continue For
            End If

            Dim downloadedMasterToken = downloadedEntry.Value.GetGithubToken(String.Empty)
            Dim localMasterToken = localMapping.GetGithubToken(String.Empty)
            If String.IsNullOrWhiteSpace(downloadedMasterToken) AndAlso Not String.IsNullOrWhiteSpace(localMasterToken) Then
                downloadedEntry.Value.SetGithubToken(localMasterToken)
                AppLogger.Info("Preserved locally saved master GitHub token during shared configuration sync.")
            End If

            For Each templateKey As String In downloadedEntry.Value.GetTemplateKeys()
                Dim downloadedInfo = downloadedEntry.Value.GetTemplateInfo(templateKey)
                Dim localInfo = localMapping.GetTemplateInfo(templateKey)

                If downloadedInfo Is Nothing OrElse localInfo Is Nothing Then
                    Continue For
                End If

                If String.IsNullOrWhiteSpace(downloadedInfo.GithubToken) AndAlso Not String.IsNullOrWhiteSpace(localInfo.GithubToken) Then
                    downloadedEntry.Value.SetTemplateInfo(templateKey, downloadedInfo.RepositoryUrl, downloadedInfo.OldMddName, downloadedInfo.Branch, localInfo.GithubToken, downloadedInfo.Visible, downloadedInfo.DisplayName)
                    AppLogger.Info("Preserved locally saved GitHub token for template during shared configuration sync: " & templateKey)
                End If
            Next
        Next
    End Sub

    Public Async Function UploadSuperUsersToGithubAsync(templateKey As String) As Task
        ApplyDefaults()
        Await UploadSharedTextFileWithFallbackAsync(
            templateKey,
            SuperUsersRepositoryPath,
            SerializeJsonStringArray(SuperUsers),
            "Update superuser list",
            "GitHub could not upload superusers.json.")
    End Function

    Public Async Function EnsureNoTemplateUploadInProgressAsync() As Task
        Dim json = Await DownloadSharedTextFileWithFallbackAsync(UploadLockRepositoryPath)
        If String.IsNullOrWhiteSpace(json) Then
            Return
        End If

        Dim properties = ParseJsonObjectProperties(json)
        Dim createdUtc = ParseUtcDate(GetJsonPropertyString(properties, "createdUtc"))
        Dim notBeforeUtc = ParseUtcDate(GetJsonPropertyString(properties, "notBeforeUtc"))

        If createdUtc.HasValue AndAlso DateTime.UtcNow.Subtract(createdUtc.Value).TotalMinutes > UploadLockStaleMinutes Then
            AppLogger.Info("Template upload lock is stale. Attempting to clear it before download.")
            Await ClearTemplateUploadLockAsync(GetJsonPropertyString(properties, "templateKey"))
            Return
        End If

        Dim uploader = GetJsonPropertyString(properties, "username")
        Dim templateName = GetJsonPropertyString(properties, "templateName")
        Dim machineName = GetJsonPropertyString(properties, "machine")
        Dim message = "A template upload is currently in progress." & Environment.NewLine & Environment.NewLine &
            "Downloads are temporarily locked so you do not copy a partial template update." & Environment.NewLine &
            "Please try download after " & UploadLockRetryMinutes.ToString() & " minutes."

        If notBeforeUtc.HasValue Then
            message &= Environment.NewLine & "Do not download before: " & notBeforeUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
        End If

        If Not String.IsNullOrWhiteSpace(templateName) Then
            message &= Environment.NewLine & "Template: " & templateName
        End If

        If Not String.IsNullOrWhiteSpace(uploader) Then
            message &= Environment.NewLine & "Upload started by: " & uploader
        End If

        If Not String.IsNullOrWhiteSpace(machineName) Then
            message &= Environment.NewLine & "Machine: " & machineName
        End If

        Throw New AppUserMessageException(message)
    End Function

    Public Async Function CreateTemplateUploadLockAsync(templateKey As String, templateName As String, repositoryUrl As String, username As String) As Task
        Dim createdUtc = DateTime.UtcNow
        Dim lines = New List(Of String) From {
            "{",
            "  ""createdUtc"": """ & EscapeJsonString(createdUtc.ToString("o")) & """,",
            "  ""notBeforeUtc"": """ & EscapeJsonString(createdUtc.AddMinutes(UploadLockRetryMinutes).ToString("o")) & """,",
            "  ""username"": """ & EscapeJsonString(username) & """,",
            "  ""templateKey"": """ & EscapeJsonString(templateKey) & """,",
            "  ""templateName"": """ & EscapeJsonString(templateName) & """,",
            "  ""repositoryUrl"": """ & EscapeJsonString(repositoryUrl) & """,",
            "  ""machine"": """ & EscapeJsonString(Environment.MachineName) & """",
            "}"
        }

        Await UploadSharedTextFileWithFallbackAsync(
            templateKey,
            UploadLockRepositoryPath,
            String.Join(Environment.NewLine, lines.ToArray()),
            "Create template upload lock",
            "GitHub could not create the shared upload lock.")

        AppLogger.Info("Created shared template upload lock.")
    End Function

    Public Async Function ClearTemplateUploadLockAsync(templateKey As String) As Task
        Try
            Await DeleteSharedTextFileWithFallbackAsync(templateKey, UploadLockRepositoryPath, "Remove template upload lock")
            AppLogger.Info("Removed shared template upload lock.")
        Catch ex As Exception
            AppLogger.Error("Could not remove shared template upload lock.", ex)
        End Try
    End Function

    Private Async Function DownloadSharedTextFileWithFallbackAsync(relativePath As String) As Task(Of String)
        Dim lastAuthException As Exception = Nothing
        Dim sharedRepositoryUrl = GetSharedConfigurationRepositoryUrl()
        If String.IsNullOrWhiteSpace(sharedRepositoryUrl) Then
            Return Nothing
        End If

        For Each githubToken As String In GetSharedConfigurationReadTokenCandidates()
            Try
                Return Await GithubRepositoryUploader.DownloadTextFileAsync(sharedRepositoryUrl, SharedConfigurationBranch, githubToken, relativePath)
            Catch ex As Exception When IsGithubAuthenticationFailure(ex)
                lastAuthException = ex
                AppLogger.Info("Shared configuration read credential failed for " & relativePath & ". Trying next credential.")
            End Try
        Next

        If lastAuthException IsNot Nothing Then
            Throw lastAuthException
        End If

        Return Nothing
    End Function

    Private Async Function UploadSharedTextFileWithFallbackAsync(templateKey As String, relativePath As String, text As String, commitMessage As String, failureMessage As String) As Task
        Dim lastAuthException As Exception = Nothing

        For Each githubToken As String In GetSharedConfigurationWriteTokenCandidates(templateKey)
            If String.IsNullOrWhiteSpace(githubToken) Then
                Continue For
            End If

            Try
                Await GithubRepositoryUploader.UploadTextFileAsync(
                    GetSharedConfigurationRepositoryUrl(),
                    SharedConfigurationBranch,
                    githubToken,
                    relativePath,
                    text,
                    commitMessage)
                Return
            Catch ex As Exception When IsGithubAuthenticationFailure(ex)
                lastAuthException = ex
                AppLogger.Info("Shared configuration write credential failed for " & relativePath & ". Trying next credential.")
            End Try
        Next

        If lastAuthException IsNot Nothing Then
            Throw New AppUserMessageException(failureMessage & " The saved shared GitHub credential was rejected. Update the master repository shared-branch token or GitHub App configuration." & Environment.NewLine & Environment.NewLine & "Details: " & lastAuthException.Message, lastAuthException)
        End If

        Throw New AppUserMessageException(failureMessage & " No shared-branch GitHub write credential is available.")
    End Function

    Private Async Function DeleteSharedTextFileWithFallbackAsync(templateKey As String, relativePath As String, commitMessage As String) As Task
        Dim lastAuthException As Exception = Nothing

        For Each githubToken As String In GetSharedConfigurationWriteTokenCandidates(templateKey)
            If String.IsNullOrWhiteSpace(githubToken) Then
                Continue For
            End If

            Try
                Await GithubRepositoryUploader.DeleteTextFileIfExistsAsync(
                    GetSharedConfigurationRepositoryUrl(),
                    SharedConfigurationBranch,
                    githubToken,
                    relativePath,
                    commitMessage)
                Return
            Catch ex As Exception When IsGithubAuthenticationFailure(ex)
                lastAuthException = ex
                AppLogger.Info("Shared configuration delete credential failed for " & relativePath & ". Trying next credential.")
            End Try
        Next

        If lastAuthException IsNot Nothing Then
            Throw lastAuthException
        End If
    End Function

    Private Iterator Function GetSharedConfigurationReadTokenCandidates() As IEnumerable(Of String)
        Yield String.Empty

        For Each githubToken As String In GetSharedConfigurationWriteTokenCandidates(String.Empty)
            If Not String.IsNullOrWhiteSpace(githubToken) Then
                Yield githubToken
            End If
        Next
    End Function

    Private Iterator Function GetMasterRepositoryBranchReadTokenCandidates() As IEnumerable(Of String)
        Dim yieldedTokens = New HashSet(Of String)(StringComparer.Ordinal)

        For Each githubToken As String In GetSharedConfigurationWriteTokenCandidates(String.Empty)
            Dim cleanedToken = If(githubToken, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(cleanedToken) OrElse yieldedTokens.Contains(cleanedToken) Then
                Continue For
            End If

            yieldedTokens.Add(cleanedToken)
            Yield cleanedToken
        Next

        Yield String.Empty
    End Function
    Private Iterator Function GetSharedConfigurationWriteTokenCandidates(templateKey As String) As IEnumerable(Of String)
        Dim yieldedTokens = New HashSet(Of String)(StringComparer.Ordinal)

        For Each githubToken As String In New String() {
            GetMasterRepositoryGithubToken(),
            GetGithubAppInstallationToken(),
            LoadSharedConfigurationGithubToken(),
            GetSharedConfigurationGithubToken()
        }
            Dim cleanedToken = If(githubToken, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(cleanedToken) OrElse yieldedTokens.Contains(cleanedToken) Then
                Continue For
            End If

            yieldedTokens.Add(cleanedToken)
            Yield cleanedToken
        Next
    End Function

    Private Shared Function IsGithubAuthenticationFailure(ex As Exception) As Boolean
        Dim message = If(ex Is Nothing, String.Empty, ex.Message)
        Return message.IndexOf("HTTP 401", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            message.IndexOf("HTTP 403", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            message.IndexOf("Bad credentials", StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    Private Shared Function IsGithubBranchListRetryableFailure(ex As Exception) As Boolean
        Dim message = If(ex Is Nothing, String.Empty, ex.Message)
        Return IsGithubAuthenticationFailure(ex) OrElse message.IndexOf("HTTP 404", StringComparison.OrdinalIgnoreCase) >= 0
    End Function
    Private Function GetSharedConfigurationWriteToken(templateKey As String) As String
        Dim masterRepositoryToken = GetMasterRepositoryGithubToken()
        If Not String.IsNullOrWhiteSpace(masterRepositoryToken) Then
            Return masterRepositoryToken
        End If

        Dim savedSharedToken = GetSharedConfigurationGithubToken()
        If Not String.IsNullOrWhiteSpace(savedSharedToken) Then
            Return savedSharedToken
        End If

        Dim bundledSharedToken = LoadSharedConfigurationGithubToken()
        If Not String.IsNullOrWhiteSpace(bundledSharedToken) Then
            Return bundledSharedToken
        End If

        Return GetGithubAppInstallationToken()
    End Function

    Private Function GetMasterRepositoryGithubToken() As String
        If RepositoryMappings Is Nothing Then
            Return String.Empty
        End If

        For Each mappingKey As String In RepositoryMappings.Keys.OrderBy(Function(key) key, StringComparer.OrdinalIgnoreCase)
            Dim mapping = RepositoryMappings(mappingKey)
            If mapping Is Nothing Then
                Continue For
            End If

            Dim githubToken = mapping.GetGithubToken(String.Empty)
            If Not String.IsNullOrWhiteSpace(githubToken) Then
                Return githubToken.Trim()
            End If
        Next

        Return String.Empty
    End Function

    Private Function GetFirstRepositoryAccessForDimensionsUrl(dimensionsUrl As String) As RepositoryAccessInfo
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return Nothing
        End If

        For Each templateKey As String In mapping.GetTemplateKeys()
            Dim accessInfo = GetRepositoryAccessForDimensionsUrl(dimensionsUrl, templateKey)
            If accessInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(accessInfo.GithubToken) Then
                Return accessInfo
            End If
        Next

        Return Nothing
    End Function

    Private Function GetFirstRepositoryAccess() As RepositoryAccessInfo
        ApplyDefaults()

        For Each dimensionsUrl As String In DimensionsUrls
            Dim accessInfo = GetFirstRepositoryAccessForDimensionsUrl(dimensionsUrl)
            If accessInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(accessInfo.GithubToken) Then
                Return accessInfo
            End If
        Next

        Return Nothing
    End Function

    Private Function GetSharedConfigurationToken() As String
        Dim masterRepositoryToken = GetMasterRepositoryGithubToken()
        If Not String.IsNullOrWhiteSpace(masterRepositoryToken) Then
            Return masterRepositoryToken
        End If

        Dim bundledSharedToken = LoadSharedConfigurationGithubToken()
        If Not String.IsNullOrWhiteSpace(bundledSharedToken) Then
            Return bundledSharedToken
        End If

        Dim savedSharedToken = GetSharedConfigurationGithubToken()
        If Not String.IsNullOrWhiteSpace(savedSharedToken) Then
            Return savedSharedToken
        End If

        Return GetGithubAppInstallationToken()
    End Function

    Private Shared Function GetGithubAppInstallationToken() As String
        Try
            Return GithubAppAuthenticator.GetInstallationToken()
        Catch ex As Exception
            AppLogger.Error("Could not get GitHub App installation token.", ex)
            Return String.Empty
        End Try
    End Function

    Private Function GetFirstRepositoryAccessCandidate() As RepositoryAccessInfo
        ApplyDefaults()

        For Each dimensionsUrl As String In DimensionsUrls
            Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
            If mapping Is Nothing Then
                Continue For
            End If

            For Each templateKey As String In mapping.GetTemplateKeys()
                Dim accessInfo = GetRepositoryAccessForDimensionsUrl(dimensionsUrl, templateKey)
                If accessInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(accessInfo.RepositoryUrl) Then
                    Return accessInfo
                End If
            Next
        Next

        Return Nothing
    End Function

    Private Function GetRepositoryAccessForDimensionsUrl(dimensionsUrl As String, templateKey As String) As RepositoryAccessInfo
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return Nothing
        End If

        Dim templateInfo = mapping.GetTemplateInfo(templateKey)
        If templateInfo Is Nothing OrElse String.IsNullOrWhiteSpace(templateInfo.RepositoryUrl) Then
            Return Nothing
        End If

        Return New RepositoryAccessInfo With {
            .RepositoryUrl = mapping.GetRepositoryUrl(templateKey),
            .Branch = If(String.IsNullOrWhiteSpace(templateInfo.Branch), DefaultRepositoryBranch, templateInfo.Branch),
            .GithubToken = mapping.GetGithubToken(templateKey)
        }
    End Function

    Public Function GetTemplateKeysForDimensionsUrl(dimensionsUrl As String) As List(Of String)
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return New List(Of String)()
        End If

        Return FilterTemplateKeys(mapping.GetTemplateKeys())
    End Function

    Public Function GetVisibleTemplateKeysForDimensionsUrl(dimensionsUrl As String) As List(Of String)
        Dim mapping = GetRepositoryMappingForDimensionsUrl(dimensionsUrl)
        If mapping Is Nothing Then
            Return New List(Of String)()
        End If

        Return FilterTemplateKeys(mapping.GetTemplateKeys(visibleOnly:=True))
    End Function

    Private Shared Function FilterTemplateKeys(templateKeys As List(Of String)) As List(Of String)
        If templateKeys Is Nothing Then
            Return New List(Of String)()
        End If

        Return templateKeys.Where(Function(templateKey) Not IsReservedTemplateBranch(templateKey)).ToList()
    End Function

    Private Function GetRepositoryMappingForDimensionsUrl(dimensionsUrl As String) As RepositoryTemplateMapping
        Dim mappingKey = GetRepositoryMappingKeyForDimensionsUrl(dimensionsUrl)
        If String.IsNullOrWhiteSpace(mappingKey) Then
            Return Nothing
        End If

        Return RepositoryMappings(mappingKey)
    End Function

    Private Function GetRepositoryMappingKeyForDimensionsUrl(dimensionsUrl As String) As String
        If RepositoryMappings Is Nothing OrElse String.IsNullOrWhiteSpace(dimensionsUrl) Then
            Return Nothing
        End If

        Dim normalizedUrl = NormalizeRepositoryMappingKey(dimensionsUrl)
        For Each mapping In RepositoryMappings
            Dim normalizedKey = NormalizeRepositoryMappingKey(mapping.Key)
            If String.IsNullOrWhiteSpace(normalizedKey) Then
                Continue For
            End If

            If normalizedUrl.Equals(normalizedKey, StringComparison.OrdinalIgnoreCase) OrElse
                normalizedUrl.StartsWith(normalizedKey & "/", StringComparison.OrdinalIgnoreCase) OrElse
                normalizedUrl.StartsWith(normalizedKey & ":", StringComparison.OrdinalIgnoreCase) Then
                Return mapping.Key
            End If
        Next

        Return Nothing
    End Function

    Public Function GetSavedPassword() As String
        Return GetSavedPasswordForUrl(DimensionsUrl)
    End Function

    Public Function GetSavedUsernameForUrl(url As String) As String
        Dim credential = GetSavedCredentialForUrl(url)
        If credential IsNot Nothing Then
            Return credential.Username
        End If

        Return If(SavedUsername, String.Empty)
    End Function

    Public Function GetSavedPasswordForUrl(url As String) As String
        Dim credential = GetSavedCredentialForUrl(url)
        Dim encryptedPassword = If(credential Is Nothing, SavedPasswordEncrypted, credential.PasswordEncrypted)

        If String.IsNullOrWhiteSpace(encryptedPassword) Then
            Return String.Empty
        End If

        Try
            Dim encryptedBytes = Convert.FromBase64String(encryptedPassword)
            Dim plainBytes = ProtectedData.Unprotect(encryptedBytes, Nothing, DataProtectionScope.CurrentUser)
            Return Encoding.UTF8.GetString(plainBytes)
        Catch
            Return String.Empty
        End Try
    End Function

    Public Sub SetSavedCredentials(username As String, password As String)
        SetSavedCredentialsForUrl(DimensionsUrl, username, password)
    End Sub

    Public Sub SetSavedCredentialsForUrl(url As String, username As String, password As String)
        Dim normalizedUrl = NormalizeDimensionsLoginUrl(url)
        If String.IsNullOrWhiteSpace(normalizedUrl) Then
            normalizedUrl = DimensionsUrl
        End If

        SaveLoginCredentials = True
        SavedUsername = If(username, String.Empty)

        Dim plainBytes = Encoding.UTF8.GetBytes(If(password, String.Empty))
        Dim encryptedBytes = ProtectedData.Protect(plainBytes, Nothing, DataProtectionScope.CurrentUser)
        SavedPasswordEncrypted = Convert.ToBase64String(encryptedBytes)

        If SavedCredentialsByUrl Is Nothing Then
            SavedCredentialsByUrl = New Dictionary(Of String, SavedLoginCredential)(StringComparer.OrdinalIgnoreCase)
        End If

        SavedCredentialsByUrl(NormalizeRepositoryMappingKey(normalizedUrl)) = New SavedLoginCredential With {
            .Username = SavedUsername,
            .PasswordEncrypted = SavedPasswordEncrypted
        }
    End Sub

    Public Sub ClearSavedCredentials()
        ClearSavedCredentialsForUrl(DimensionsUrl)
    End Sub

    Public Sub ClearSavedCredentialsForUrl(url As String)
        Dim normalizedKey = NormalizeRepositoryMappingKey(NormalizeDimensionsLoginUrl(url))
        If SavedCredentialsByUrl IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(normalizedKey) AndAlso SavedCredentialsByUrl.ContainsKey(normalizedKey) Then
            SavedCredentialsByUrl.Remove(normalizedKey)
        End If

        SaveLoginCredentials = SavedCredentialsByUrl IsNot Nothing AndAlso SavedCredentialsByUrl.Count > 0
        SavedUsername = String.Empty
        SavedPasswordEncrypted = String.Empty
    End Sub

    Private Function GetSavedCredentialForUrl(url As String) As SavedLoginCredential
        If SavedCredentialsByUrl Is Nothing Then
            Return Nothing
        End If

        Dim normalizedKey = NormalizeRepositoryMappingKey(NormalizeDimensionsLoginUrl(url))
        If Not String.IsNullOrWhiteSpace(normalizedKey) AndAlso SavedCredentialsByUrl.ContainsKey(normalizedKey) Then
            Return SavedCredentialsByUrl(normalizedKey)
        End If

        Return Nothing
    End Function

    Public Sub SelectDimensionsUrl(url As String)
        DimensionsUrl = NormalizeDimensionsLoginUrl(url)
        ApplyDefaults()
    End Sub

    Public Sub AddDimensionsUrl(url As String)
        Dim normalizedUrl = NormalizeDimensionsLoginUrl(url)
        If String.IsNullOrWhiteSpace(normalizedUrl) Then
            Return
        End If

        DimensionsUrls = NormalizeUrls(DimensionsUrls)
        If Not DimensionsUrls.Contains(normalizedUrl) Then
            DimensionsUrls.Add(normalizedUrl)
        End If

        DimensionsUrl = normalizedUrl
    End Sub

    Public Sub RemoveDimensionsUrl(url As String)
        Dim normalizedUrl = NormalizeDimensionsLoginUrl(url)
        If String.IsNullOrWhiteSpace(normalizedUrl) Then
            Return
        End If

        Dim normalizedKey = NormalizeRepositoryMappingKey(normalizedUrl)
        DimensionsUrls = NormalizeUrls(DimensionsUrls).
            Where(Function(existingUrl) Not String.Equals(NormalizeRepositoryMappingKey(existingUrl), normalizedKey, StringComparison.OrdinalIgnoreCase)).
            ToList()

        If RepositoryMappings IsNot Nothing Then
            For Each mappingKey As String In RepositoryMappings.Keys.ToList()
                If String.Equals(NormalizeRepositoryMappingKey(mappingKey), normalizedKey, StringComparison.OrdinalIgnoreCase) Then
                    RepositoryMappings.Remove(mappingKey)
                End If
            Next
        End If

        If SavedCredentialsByUrl IsNot Nothing AndAlso SavedCredentialsByUrl.ContainsKey(normalizedKey) Then
            SavedCredentialsByUrl.Remove(normalizedKey)
        End If

        If String.Equals(NormalizeRepositoryMappingKey(DimensionsUrl), normalizedKey, StringComparison.OrdinalIgnoreCase) Then
            DimensionsUrl = If(DimensionsUrls.Count > 0, DimensionsUrls(0), String.Empty)
        End If
    End Sub

    Private Shared Function ReadSettingsFile(path As String) As Dictionary(Of String, String)
        Dim values = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

        For Each line In File.ReadAllLines(path)
            Dim separatorIndex = line.IndexOf("="c)
            If separatorIndex <= 0 Then
                Continue For
            End If

            Dim key = line.Substring(0, separatorIndex)
            Dim encodedValue = line.Substring(separatorIndex + 1)
            values(key) = Encoding.UTF8.GetString(Convert.FromBase64String(encodedValue))
        Next

        Return values
    End Function

    Private Shared Function GetValue(values As Dictionary(Of String, String), key As String) As String
        If values.ContainsKey(key) Then
            Return values(key)
        End If

        Return Nothing
    End Function

    Private Shared Function GetBooleanValue(values As Dictionary(Of String, String), key As String) As Boolean
        Dim rawValue = GetValue(values, key)
        Dim parsedValue As Boolean
        If Boolean.TryParse(rawValue, parsedValue) Then
            Return parsedValue
        End If

        Return False
    End Function

    Private Shared Function CreateLine(key As String, value As String) As String
        Dim encodedValue = Convert.ToBase64String(Encoding.UTF8.GetBytes(If(value, String.Empty)))
        Return key & "=" & encodedValue
    End Function

    Private Function SerializeSavedCredentials() As String
        Dim lines = New List(Of String)()
        Dim normalizedCredentials = NormalizeSavedCredentials(SavedCredentialsByUrl)

        For Each key As String In normalizedCredentials.Keys.OrderBy(Function(value) value, StringComparer.OrdinalIgnoreCase)
            Dim credential = normalizedCredentials(key)
            lines.Add(Uri.EscapeDataString(key) & Convert.ToChar(9) &
                Convert.ToBase64String(Encoding.UTF8.GetBytes(If(credential.Username, String.Empty))) & Convert.ToChar(9) &
                If(credential.PasswordEncrypted, String.Empty))
        Next

        Return String.Join(Environment.NewLine, lines.ToArray())
    End Function

    Private Shared Function ParseSavedCredentials(value As String) As Dictionary(Of String, SavedLoginCredential)
        Dim credentials = New Dictionary(Of String, SavedLoginCredential)(StringComparer.OrdinalIgnoreCase)
        If String.IsNullOrWhiteSpace(value) Then
            Return credentials
        End If

        For Each line As String In value.Split(New String() {Environment.NewLine}, StringSplitOptions.RemoveEmptyEntries)
            Dim parts = line.Split(Convert.ToChar(9))
            If parts.Length < 3 Then
                Continue For
            End If

            Dim key = NormalizeRepositoryMappingKey(Uri.UnescapeDataString(parts(0)))
            If String.IsNullOrWhiteSpace(key) Then
                Continue For
            End If

            Dim username = String.Empty
            Try
                username = Encoding.UTF8.GetString(Convert.FromBase64String(parts(1)))
            Catch
                username = String.Empty
            End Try

            credentials(key) = New SavedLoginCredential With {
                .Username = username,
                .PasswordEncrypted = parts(2)
            }
        Next

        Return credentials
    End Function

    Private Shared Function LoadRepositoryMappings() As Dictionary(Of String, RepositoryTemplateMapping)
        Dim mappings = New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)

        If Not File.Exists(RepositoryMappingsPath) AndAlso File.Exists(LegacyRepositoryMappingsPath) Then
            Try
                Directory.CreateDirectory(Path.GetDirectoryName(RepositoryMappingsPath))
                File.Copy(LegacyRepositoryMappingsPath, RepositoryMappingsPath, overwrite:=False)
            Catch
            End Try
        End If

        Try
            Dim json = LoadRepositoryMappingsJson()
            mappings = ParseRepositoryMappingsJson(json)
            ResetLegacyV1RepositoryMappingsForV2(mappings)
        Catch
        End Try

        If mappings.Count = 0 Then
            Dim defaultMapping = New RepositoryTemplateMapping()
            defaultMapping.MasterRepositoryUrl = DefaultClassicRepositoryUrl
            mappings(DefaultDimensionsRepositoryHost) = defaultMapping
        End If

        Return mappings
    End Function

    Private Shared Sub ResetLegacyV1RepositoryMappingsForV2(mappings As Dictionary(Of String, RepositoryTemplateMapping))
        If mappings Is Nothing Then
            Return
        End If

        For Each mappingKey As String In mappings.Keys.ToList()
            Dim mapping = mappings(mappingKey)
            If Not IsLegacyV1RepositoryMapping(mapping) Then
                Continue For
            End If

            Dim replacement = New RepositoryTemplateMapping()
            replacement.MasterRepositoryUrl = DefaultClassicRepositoryUrl

            Dim existingToken = mapping.GetGithubToken(String.Empty)
            If Not String.IsNullOrWhiteSpace(existingToken) Then
                replacement.SetGithubToken(existingToken)
            End If

            mappings(mappingKey) = replacement
        Next
    End Sub

    Private Shared Function IsLegacyV1RepositoryMapping(mapping As RepositoryTemplateMapping) As Boolean
        If mapping Is Nothing Then
            Return False
        End If

        Dim masterRepositoryUrl = If(mapping.GetMasterRepositoryUrl(), String.Empty)
        If masterRepositoryUrl.IndexOf("github.com/praneetpant/SHELL5", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            masterRepositoryUrl.IndexOf("github.com/praneetpant/Templates2026", StringComparison.OrdinalIgnoreCase) >= 0 Then
            Return True
        End If

        Dim templateKeys = mapping.GetTemplateKeys()
        If templateKeys.Count = 0 OrElse templateKeys.Any(Function(templateKey) Not String.Equals(templateKey, "classic", StringComparison.OrdinalIgnoreCase) AndAlso Not String.Equals(templateKey, "modern", StringComparison.OrdinalIgnoreCase)) Then
            Return False
        End If

        Return templateKeys.Any(Function(templateKey)
                                    Dim oldMddName = If(mapping.GetOldMddName(templateKey), String.Empty)
                                    Return String.Equals(oldMddName, DefaultClassicOldMddName, StringComparison.OrdinalIgnoreCase) OrElse
                                        String.Equals(oldMddName, DefaultModernOldMddName, StringComparison.OrdinalIgnoreCase)
                                End Function)
    End Function

    Private Shared Function ParseRepositoryMappingsJson(json As String) As Dictionary(Of String, RepositoryTemplateMapping)
        Dim mappings = New Dictionary(Of String, RepositoryTemplateMapping)(StringComparer.OrdinalIgnoreCase)
        Dim rootProperties = ParseJsonObjectProperties(json)

        For Each rootProperty In rootProperties
            Dim key = rootProperty.Key.Trim()
            Dim value = rootProperty.Value.Trim()

            If String.IsNullOrWhiteSpace(key) OrElse String.IsNullOrWhiteSpace(value) Then
                Continue For
            End If

            If value.StartsWith("""", StringComparison.Ordinal) Then
                Dim legacyMapping = New RepositoryTemplateMapping With {
                    .MasterRepositoryUrl = UnquoteJsonString(value)
                }
                legacyMapping.SetTemplateInfo("classic", legacyMapping.MasterRepositoryUrl, DefaultClassicOldMddName, DefaultRepositoryBranch)
                mappings(key) = legacyMapping
                Continue For
            End If

            If Not value.StartsWith("{", StringComparison.Ordinal) Then
                Continue For
            End If

            Dim repositoryMapping = New RepositoryTemplateMapping()
            Dim templateProperties = ParseJsonObjectProperties(value)
            repositoryMapping.MasterRepositoryUrl = GetJsonPropertyString(templateProperties, "masterRepositoryUrl")
            If String.IsNullOrWhiteSpace(repositoryMapping.MasterRepositoryUrl) Then
                repositoryMapping.MasterRepositoryUrl = GetJsonPropertyString(templateProperties, "repositoryUrl")
            End If
            If String.IsNullOrWhiteSpace(repositoryMapping.MasterRepositoryUrl) Then
                repositoryMapping.MasterRepositoryUrl = GetJsonPropertyString(templateProperties, "repoUrl")
            End If
            If String.IsNullOrWhiteSpace(repositoryMapping.MasterRepositoryUrl) Then
                repositoryMapping.MasterRepositoryUrl = GetJsonPropertyString(templateProperties, "url")
            End If

            Dim masterGithubToken = GetJsonPropertyString(templateProperties, "githubToken")
            If String.IsNullOrWhiteSpace(masterGithubToken) Then
                masterGithubToken = GetJsonPropertyString(templateProperties, "token")
            End If
            If String.IsNullOrWhiteSpace(masterGithubToken) Then
                masterGithubToken = GetJsonPropertyString(templateProperties, "accessToken")
            End If
            If String.IsNullOrWhiteSpace(masterGithubToken) Then
                masterGithubToken = UnprotectValue(GetJsonPropertyString(templateProperties, "githubTokenEncrypted"))
            End If
            If Not String.IsNullOrWhiteSpace(masterGithubToken) Then
                repositoryMapping.SetGithubToken(masterGithubToken)
            End If

            If templateProperties.ContainsKey("deletedTemplates") Then
                For Each deletedTemplateKey As String In ParseJsonStringArray(templateProperties("deletedTemplates"))
                    repositoryMapping.MarkTemplateDeleted(deletedTemplateKey)
                Next
            End If

            For Each templateProperty In templateProperties
                Dim templateKey = templateProperty.Key.Trim()
                Dim templateValue = templateProperty.Value.Trim()

                If IsRepositoryMappingMetadataKey(templateKey) Then
                    Continue For
                End If

                If templateValue.StartsWith("""", StringComparison.Ordinal) Then
                    If String.IsNullOrWhiteSpace(repositoryMapping.MasterRepositoryUrl) Then
                        repositoryMapping.MasterRepositoryUrl = UnquoteJsonString(templateValue)
                    End If
                    repositoryMapping.SetTemplateInfo(templateKey, repositoryMapping.GetMasterRepositoryUrl(), String.Empty, templateKey)
                ElseIf templateValue.StartsWith("{", StringComparison.Ordinal) Then
                    Dim templateDetails = ParseJsonObjectProperties(templateValue)
                    Dim repositoryUrl = GetJsonPropertyString(templateDetails, "repositoryUrl")
                    If String.IsNullOrWhiteSpace(repositoryUrl) Then
                        repositoryUrl = GetJsonPropertyString(templateDetails, "repoUrl")
                    End If
                    If String.IsNullOrWhiteSpace(repositoryUrl) Then
                        repositoryUrl = GetJsonPropertyString(templateDetails, "url")
                    End If
                    If String.IsNullOrWhiteSpace(repositoryMapping.MasterRepositoryUrl) AndAlso Not String.IsNullOrWhiteSpace(repositoryUrl) Then
                        repositoryMapping.MasterRepositoryUrl = repositoryUrl
                    End If
                    If String.IsNullOrWhiteSpace(repositoryUrl) Then
                        repositoryUrl = repositoryMapping.GetMasterRepositoryUrl()
                    End If

                    Dim displayName = GetJsonPropertyString(templateDetails, "displayName")
                    If String.IsNullOrWhiteSpace(displayName) Then
                        displayName = GetJsonPropertyString(templateDetails, "name")
                    End If

                    Dim oldMddName = GetJsonPropertyString(templateDetails, "oldMddName")
                    If String.IsNullOrWhiteSpace(oldMddName) Then
                        oldMddName = GetJsonPropertyString(templateDetails, "oldProjectName")
                    End If

                    Dim branch = GetJsonPropertyString(templateDetails, "branch")
                    If String.IsNullOrWhiteSpace(branch) Then
                        branch = GetJsonPropertyString(templateDetails, "defaultBranch")
                    End If

                    Dim githubToken = GetJsonPropertyString(templateDetails, "githubToken")
                    If String.IsNullOrWhiteSpace(githubToken) Then
                        githubToken = GetJsonPropertyString(templateDetails, "token")
                    End If
                    If String.IsNullOrWhiteSpace(githubToken) Then
                        githubToken = GetJsonPropertyString(templateDetails, "accessToken")
                    End If
                    If String.IsNullOrWhiteSpace(githubToken) Then
                        githubToken = UnprotectValue(GetJsonPropertyString(templateDetails, "githubTokenEncrypted"))
                    End If

                    Dim visible = GetJsonPropertyBoolean(templateDetails, "visible", True)
                    Dim sortOrder = GetJsonPropertyInteger(templateDetails, "sortOrder", -1)
                    repositoryMapping.SetTemplateInfo(templateKey, repositoryUrl, oldMddName, branch, githubToken, visible, displayName, sortOrder)
                End If
            Next

            If repositoryMapping.GetTemplateKeys().Count > 0 OrElse
                repositoryMapping.GetDeletedTemplateKeys().Count > 0 OrElse
                Not String.IsNullOrWhiteSpace(repositoryMapping.GetMasterRepositoryUrl()) OrElse
                Not String.IsNullOrWhiteSpace(repositoryMapping.GetGithubToken(String.Empty)) Then
                mappings(key) = repositoryMapping
            End If
        Next

        Return mappings
    End Function

    Private Shared Function IsRepositoryMappingMetadataKey(key As String) As Boolean
        Return String.Equals(key, "repositoryUrl", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "masterRepositoryUrl", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "repoUrl", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "url", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "githubToken", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "githubTokenEncrypted", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "dimensionsUrl", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "deletedTemplates", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "sortOrder", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "token", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(key, "accessToken", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Shared Function LoadRepositoryMappingsJson() As String
        If File.Exists(RepositoryMappingsPath) Then
            Return File.ReadAllText(RepositoryMappingsPath)
        End If

        Using stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MercurySurveyProgramming.repositories.json")
            If stream IsNot Nothing Then
                Using reader = New StreamReader(stream, Encoding.UTF8)
                    Return reader.ReadToEnd()
                End Using
            End If
        End Using

        Return "{" &
               """" & DefaultDimensionsRepositoryHost & """: {" &
               """repositoryUrl"": """ & DefaultClassicRepositoryUrl & """," &
               """githubToken"": """"," &
               """githubTokenEncrypted"": """"}" &
               "}"
    End Function

    Private Sub SaveRepositoryMappings()
        Try
            Directory.CreateDirectory(Path.GetDirectoryName(RepositoryMappingsPath))
            File.WriteAllText(RepositoryMappingsPath, SerializeLocalBootstrapRepositoryMappingsJson())
        Catch ex As Exception
            AppLogger.Error("Could not save repository mappings.", ex)
        End Try
    End Sub

    Public Shared Sub DeleteTransientRepositoryJsonCaches()
        For Each stalePath As String In New String() {RepositoryMappingsPath, LegacyRepositoryMappingsPath}
            Try
                If File.Exists(stalePath) Then
                    File.Delete(stalePath)
                    AppLogger.Info("Deleted stale repository JSON cache: " & stalePath)
                End If
            Catch ex As Exception
                AppLogger.Error("Could not delete stale repository JSON cache: " & stalePath, ex)
            End Try
        Next
    End Sub

    Private Function SerializeLocalBootstrapRepositoryMappingsJson() As String
        Dim lines = New List(Of String) From {"{"}
        Dim orderedMappings = RepositoryMappings.Keys.OrderBy(Function(key) key, StringComparer.OrdinalIgnoreCase).ToList()

        For index As Integer = 0 To orderedMappings.Count - 1
            Dim key = orderedMappings(index)
            Dim suffix = If(index = orderedMappings.Count - 1, String.Empty, ",")
            Dim mapping = RepositoryMappings(key)
            Dim dimensionsUrl = CreateDimensionsUrlFromMappingKey(key)

            lines.Add("  """ & EscapeJsonString(key) & """: {")
            lines.Add("    ""dimensionsUrl"": """ & EscapeJsonString(dimensionsUrl) & """,")
            lines.Add("    ""repositoryUrl"": """ & EscapeJsonString(mapping.GetMasterRepositoryUrl()) & """,")
            lines.Add("    ""githubToken"": """",")
            lines.Add("    ""githubTokenEncrypted"": """ & EscapeJsonString(ProtectSharedValue(mapping.GetGithubToken(String.Empty))) & """")
            lines.Add("  }" & suffix)
        Next

        lines.Add("}")
        Return String.Join(Environment.NewLine, lines.ToArray())
    End Function
    Private Function SerializeRepositoryMappingsJson() As String
        Dim lines = New List(Of String) From {"{"}
        Dim orderedMappings = RepositoryMappings.Keys.OrderBy(Function(key) key, StringComparer.OrdinalIgnoreCase).ToList()

        For index As Integer = 0 To orderedMappings.Count - 1
            Dim key = orderedMappings(index)
            Dim suffix = If(index = orderedMappings.Count - 1, String.Empty, ",")
            Dim mapping = RepositoryMappings(key)
            Dim templateKeys = mapping.GetTemplateKeys()
            Dim deletedTemplateKeys = mapping.GetDeletedTemplateKeys()

            lines.Add("  """ & EscapeJsonString(key) & """: {")

            Dim entries = New List(Of String) From {
                "    ""repositoryUrl"": """ & EscapeJsonString(mapping.GetMasterRepositoryUrl()) & """",
                "    ""githubToken"": """"",
                "    ""githubTokenEncrypted"": """ & EscapeJsonString(ProtectSharedValue(mapping.GetGithubToken(String.Empty))) & """"
            }

            If deletedTemplateKeys.Count > 0 Then
                Dim deletedLines = New List(Of String) From {"    ""deletedTemplates"": ["}
                For deletedIndex As Integer = 0 To deletedTemplateKeys.Count - 1
                    Dim deletedSuffix = If(deletedIndex = deletedTemplateKeys.Count - 1, String.Empty, ",")
                    deletedLines.Add("      """ & EscapeJsonString(deletedTemplateKeys(deletedIndex)) & """" & deletedSuffix)
                Next
                deletedLines.Add("    ]")
                entries.Add(String.Join(Environment.NewLine, deletedLines.ToArray()))
            End If

            For Each templateKey As String In templateKeys
                Dim templateInfo = mapping.GetTemplateInfo(templateKey)
                If templateInfo Is Nothing Then
                    Continue For
                End If

                Dim templateLines = New List(Of String) From {
                    "    """ & EscapeJsonString(templateKey) & """: {",
                    "      ""displayName"": """ & EscapeJsonString(templateInfo.DisplayName) & """" & ",",
                    "      ""sortOrder"": " & templateInfo.SortOrder.ToString(CultureInfo.InvariantCulture) & ",",
                    "      ""branch"": """ & EscapeJsonString(templateInfo.Branch) & """" & ",",
                    "      ""oldMddName"": """ & EscapeJsonString(templateInfo.OldMddName) & """" & ",",
                    "      ""visible"": " & If(templateInfo.Visible, "true", "false"),
                    "    }"
                }
                entries.Add(String.Join(Environment.NewLine, templateLines.ToArray()))
            Next

            For entryIndex As Integer = 0 To entries.Count - 1
                Dim entrySuffix = If(entryIndex = entries.Count - 1, String.Empty, ",")
                lines.Add(entries(entryIndex) & entrySuffix)
            Next

            lines.Add("  }" & suffix)
        Next

        lines.Add("}")
        Return String.Join(Environment.NewLine, lines.ToArray())
    End Function
    Private Shared Function NormalizeRepositoryMappingKey(value As String) As String
        Dim normalized = If(value, String.Empty).Trim().ToLowerInvariant()
        normalized = Regex.Replace(normalized, "^https?://", String.Empty)
        normalized = normalized.Trim("/"c, " "c)
        Return normalized
    End Function

    Private Shared Function GetRepositoryMappingStorageKey(value As String) As String
        Dim cleaned = NormalizeDimensionsLoginUrl(value)
        Dim uri As Uri = Nothing
        If Uri.TryCreate(cleaned, UriKind.Absolute, uri) AndAlso
            Regex.IsMatch(uri.Host, "^dimensions\d+\.mercuryanalytics\.com$", RegexOptions.IgnoreCase) Then
            Return uri.Host.ToLowerInvariant()
        End If

        Return NormalizeRepositoryMappingKey(cleaned)
    End Function

    Public Shared Function NormalizeTemplateKey(value As String) As String
        Dim cleaned = If(value, String.Empty).Trim().ToLowerInvariant()
        cleaned = Regex.Replace(cleaned, "[^a-z0-9_-]+", "_")
        cleaned = Regex.Replace(cleaned, "_+", "_").Trim("_"c, "-"c)
        Return cleaned
    End Function

    Private Shared Function IsReservedTemplateBranch(value As String) As Boolean
        Dim cleaned = If(value, String.Empty).Trim()
        Dim normalized = NormalizeTemplateKey(cleaned)
        Return String.Equals(cleaned, SharedConfigurationBranch, StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(cleaned, "shared", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(normalized, "main", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(normalized, "master", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(normalized, "shared", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(normalized, NormalizeTemplateKey(SharedConfigurationBranch), StringComparison.OrdinalIgnoreCase)
    End Function

    Public Shared Function IsFallbackTemplateDisplayName(templateKey As String, displayName As String) As Boolean
        Dim cleanedDisplayName = If(displayName, String.Empty).Trim()
        If String.IsNullOrWhiteSpace(cleanedDisplayName) Then
            Return True
        End If

        Return String.Equals(cleanedDisplayName, FormatTemplateDisplayName(templateKey), StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(NormalizeTemplateKey(cleanedDisplayName), NormalizeTemplateKey(templateKey), StringComparison.OrdinalIgnoreCase)
    End Function
    Public Shared Function FormatTemplateDisplayName(templateKey As String) As String
        Dim cleanedKey = If(templateKey, String.Empty).Trim()
        If String.IsNullOrWhiteSpace(cleanedKey) Then
            Return "Template"
        End If

        Return Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(cleanedKey.Replace("_", " ").Replace("-", " "))
    End Function

    Private Shared Function CreateDimensionsUrlFromMappingKey(value As String) As String
        Dim cleaned = If(value, String.Empty).Trim()
        If String.IsNullOrWhiteSpace(cleaned) Then
            Return String.Empty
        End If

        Return NormalizeDimensionsLoginUrl(cleaned)
    End Function

    Private Shared Function NormalizeDimensionsLoginUrl(value As String) As String
        Dim cleaned = If(value, String.Empty).Trim()
        If String.IsNullOrWhiteSpace(cleaned) Then
            Return String.Empty
        End If

        If Not cleaned.StartsWith("http://", StringComparison.OrdinalIgnoreCase) AndAlso
            Not cleaned.StartsWith("https://", StringComparison.OrdinalIgnoreCase) Then
            cleaned = "http://" & cleaned.Trim("/"c, " "c)
        End If

        Dim uri As Uri = Nothing
        If Uri.TryCreate(cleaned, UriKind.Absolute, uri) Then
            If Regex.IsMatch(uri.Host, "^dimensions\d+\.mercuryanalytics\.com$", RegexOptions.IgnoreCase) AndAlso
                (String.IsNullOrWhiteSpace(uri.AbsolutePath) OrElse String.Equals(uri.AbsolutePath, "/", StringComparison.Ordinal)) Then
                Return "http://" & uri.Host.ToLowerInvariant() & "/SPSSMR/DimensionNet/"
            End If
        End If

        Return cleaned
    End Function

    Private Shared Function EscapeJsonString(value As String) As String
        Return If(value, String.Empty).Replace("\", "\\").Replace("""", "\""")
    End Function

    Private Shared Function UnescapeJsonString(value As String) As String
        Return If(value, String.Empty).Replace("\""", """").Replace("\\", "\")
    End Function

    Private Shared Function UnquoteJsonString(value As String) As String
        Dim trimmedValue = If(value, String.Empty).Trim()
        If trimmedValue.Length >= 2 AndAlso trimmedValue.StartsWith("""", StringComparison.Ordinal) AndAlso trimmedValue.EndsWith("""", StringComparison.Ordinal) Then
            Return UnescapeJsonString(trimmedValue.Substring(1, trimmedValue.Length - 2)).Trim()
        End If

        Return UnescapeJsonString(trimmedValue).Trim()
    End Function

    Private Shared Function GetJsonPropertyString(properties As Dictionary(Of String, String), propertyName As String) As String
        If properties.ContainsKey(propertyName) Then
            Return UnquoteJsonString(properties(propertyName))
        End If

        Return Nothing
    End Function

    Private Shared Function ParseUtcDate(value As String) As DateTime?
        If String.IsNullOrWhiteSpace(value) Then
            Return Nothing
        End If

        Dim parsedValue As DateTime
        If DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal Or DateTimeStyles.AdjustToUniversal, parsedValue) Then
            Return parsedValue
        End If

        Return Nothing
    End Function

    Private Shared Function ProtectValue(value As String) As String
        If String.IsNullOrWhiteSpace(value) Then
            Return String.Empty
        End If

        Try
            Dim plainBytes = Encoding.UTF8.GetBytes(value)
            Dim encryptedBytes = ProtectedData.Protect(plainBytes, Nothing, DataProtectionScope.CurrentUser)
            Return Convert.ToBase64String(encryptedBytes)
        Catch
            Return String.Empty
        End Try
    End Function

    Private Shared Function UnprotectValue(value As String) As String
        If String.IsNullOrWhiteSpace(value) Then
            Return String.Empty
        End If

        If value.StartsWith(SharedProtectedPrefix, StringComparison.OrdinalIgnoreCase) Then
            Return UnprotectSharedValue(value)
        End If

        Try
            Dim encryptedBytes = Convert.FromBase64String(value)
            Dim plainBytes = ProtectedData.Unprotect(encryptedBytes, Nothing, DataProtectionScope.CurrentUser)
            Return Encoding.UTF8.GetString(plainBytes)
        Catch
            Return String.Empty
        End Try
    End Function

    Private Shared Function LoadSharedConfigurationGithubToken() As String
        If Not File.Exists(SharedConfigurationTokenPath) Then
            Return String.Empty
        End If

        Try
            Dim rawText = File.ReadAllText(SharedConfigurationTokenPath).Trim()
            If String.IsNullOrWhiteSpace(rawText) Then
                Return String.Empty
            End If

            Dim properties = ParseSimpleTokenFile(rawText)
            If properties.ContainsKey("githubTokenEncrypted") Then
                Dim decrypted = UnprotectValue(properties("githubTokenEncrypted"))
                If Not String.IsNullOrWhiteSpace(decrypted) Then
                    Return decrypted
                End If
            End If

            If properties.ContainsKey("githubToken") Then
                Return properties("githubToken").Trim()
            End If

            If properties.ContainsKey("token") Then
                Return properties("token").Trim()
            End If

            Return rawText.Split({Convert.ToChar(13), Convert.ToChar(10)}, StringSplitOptions.RemoveEmptyEntries)(0).Trim()
        Catch ex As Exception
            AppLogger.Error("Could not read shared configuration GitHub token.", ex)
            Return String.Empty
        End Try
    End Function

    Private Shared Function ParseSimpleTokenFile(rawText As String) As Dictionary(Of String, String)
        Dim values = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

        For Each line As String In rawText.Split({Convert.ToChar(13), Convert.ToChar(10)}, StringSplitOptions.RemoveEmptyEntries)
            Dim cleanedLine = line.Trim()
            If String.IsNullOrWhiteSpace(cleanedLine) OrElse cleanedLine.StartsWith("#", StringComparison.Ordinal) Then
                Continue For
            End If

            Dim separatorIndex = cleanedLine.IndexOf("="c)
            If separatorIndex <= 0 Then
                Continue For
            End If

            values(cleanedLine.Substring(0, separatorIndex).Trim()) = cleanedLine.Substring(separatorIndex + 1).Trim()
        Next

        Return values
    End Function

    Private Shared Function ContainsAnyGithubToken(mappings As Dictionary(Of String, RepositoryTemplateMapping)) As Boolean
        If mappings Is Nothing Then
            Return False
        End If

        For Each mapping In mappings.Values
            If mapping Is Nothing Then
                Continue For
            End If

            For Each templateKey As String In mapping.GetTemplateKeys()
                If Not String.IsNullOrWhiteSpace(mapping.GetGithubToken(templateKey)) Then
                    Return True
                End If
            Next
        Next

        Return False
    End Function

    Private Shared Function ProtectSharedValue(value As String) As String
        If String.IsNullOrWhiteSpace(value) Then
            Return String.Empty
        End If

        Try
            Using aes = New AesManaged()
                aes.KeySize = 256
                aes.BlockSize = 128
                aes.Mode = CipherMode.CBC
                aes.Padding = PaddingMode.PKCS7
                aes.Key = GetSharedProtectionKey()
                aes.GenerateIV()

                Dim plainBytes = Encoding.UTF8.GetBytes(value)
                Using output = New MemoryStream()
                    output.Write(aes.IV, 0, aes.IV.Length)
                    Using crypto = New CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write)
                        crypto.Write(plainBytes, 0, plainBytes.Length)
                        crypto.FlushFinalBlock()
                    End Using

                    Return SharedProtectedPrefix & Convert.ToBase64String(output.ToArray())
                End Using
            End Using
        Catch
            Return String.Empty
        End Try
    End Function

    Private Shared Function UnprotectSharedValue(value As String) As String
        Try
            Dim payload = value.Substring(SharedProtectedPrefix.Length)
            Dim allBytes = Convert.FromBase64String(payload)
            If allBytes.Length <= 16 Then
                Return String.Empty
            End If

            Dim iv(15) As Byte
            Dim cipherBytes(allBytes.Length - 17) As Byte
            Buffer.BlockCopy(allBytes, 0, iv, 0, iv.Length)
            Buffer.BlockCopy(allBytes, iv.Length, cipherBytes, 0, cipherBytes.Length)

            Using aes = New AesManaged()
                aes.KeySize = 256
                aes.BlockSize = 128
                aes.Mode = CipherMode.CBC
                aes.Padding = PaddingMode.PKCS7
                aes.Key = GetSharedProtectionKey()
                aes.IV = iv

                Using input = New MemoryStream(cipherBytes)
                    Using crypto = New CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read)
                        Using reader = New StreamReader(crypto, Encoding.UTF8)
                            Return reader.ReadToEnd()
                        End Using
                    End Using
                End Using
            End Using
        Catch
            Return String.Empty
        End Try
    End Function

    Private Shared Function GetSharedProtectionKey() As Byte()
        Using sha = SHA256.Create()
            Return sha.ComputeHash(Encoding.UTF8.GetBytes(SharedProtectionPurpose))
        End Using
    End Function

    Private Shared Function ParseJsonObjectProperties(json As String) As Dictionary(Of String, String)
        Dim properties = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Dim text = If(json, String.Empty)
        Dim index = 0

        SkipWhiteSpace(text, index)
        If index < text.Length AndAlso text(index) = "{"c Then
            index += 1
        End If

        While index < text.Length
            SkipWhiteSpaceAndCommas(text, index)
            If index >= text.Length OrElse text(index) = "}"c Then
                Exit While
            End If

            If text(index) <> """"c Then
                index += 1
                Continue While
            End If

            Dim key = ReadJsonString(text, index)
            SkipWhiteSpace(text, index)
            If index >= text.Length OrElse text(index) <> ":"c Then
                Continue While
            End If

            index += 1
            SkipWhiteSpace(text, index)
            Dim valueStart = index
            Dim valueEnd = FindJsonValueEnd(text, index)

            If valueEnd > valueStart Then
                properties(key) = text.Substring(valueStart, valueEnd - valueStart).Trim()
            End If

            index = valueEnd
        End While

        Return properties
    End Function

    Private Shared Sub SkipWhiteSpace(text As String, ByRef index As Integer)
        While index < text.Length AndAlso Char.IsWhiteSpace(text(index))
            index += 1
        End While
    End Sub

    Private Shared Sub SkipWhiteSpaceAndCommas(text As String, ByRef index As Integer)
        While index < text.Length AndAlso (Char.IsWhiteSpace(text(index)) OrElse text(index) = ","c)
            index += 1
        End While
    End Sub

    Private Shared Function ReadJsonString(text As String, ByRef index As Integer) As String
        Dim builder = New StringBuilder()
        If index >= text.Length OrElse text(index) <> """"c Then
            Return String.Empty
        End If

        index += 1
        While index < text.Length
            Dim currentChar = text(index)
            If currentChar = "\"c AndAlso index + 1 < text.Length Then
                builder.Append(currentChar)
                index += 1
                builder.Append(text(index))
            ElseIf currentChar = """"c Then
                index += 1
                Return UnescapeJsonString(builder.ToString())
            Else
                builder.Append(currentChar)
            End If

            index += 1
        End While

        Return UnescapeJsonString(builder.ToString())
    End Function

    Private Shared Function FindJsonValueEnd(text As String, startIndex As Integer) As Integer
        If startIndex >= text.Length Then
            Return startIndex
        End If

        If text(startIndex) = """"c Then
            Dim tempIndex = startIndex
            ReadJsonString(text, tempIndex)
            Return tempIndex
        End If

        If text(startIndex) = "{"c Then
            Dim depth = 0
            Dim index = startIndex

            While index < text.Length
                If text(index) = """"c Then
                    ReadJsonString(text, index)
                    Continue While
                End If

                If text(index) = "{"c Then
                    depth += 1
                ElseIf text(index) = "}"c Then
                    depth -= 1
                    If depth = 0 Then
                        Return index + 1
                    End If
                End If

                index += 1
            End While

            Return text.Length
        End If

        Dim simpleIndex = startIndex
        While simpleIndex < text.Length AndAlso text(simpleIndex) <> ","c AndAlso text(simpleIndex) <> "}"c
            simpleIndex += 1
        End While

        Return simpleIndex
    End Function

    Private Shared Function GetJsonPropertyBoolean(properties As Dictionary(Of String, String), propertyName As String, defaultValue As Boolean) As Boolean
        If properties Is Nothing OrElse Not properties.ContainsKey(propertyName) Then
            Return defaultValue
        End If

        Dim rawValue = properties(propertyName).Trim()
        If rawValue.StartsWith("""", StringComparison.Ordinal) Then
            rawValue = UnquoteJsonString(rawValue)
        End If

        Dim parsedValue As Boolean
        If Boolean.TryParse(rawValue, parsedValue) Then
            Return parsedValue
        End If

        Return defaultValue
    End Function
    Private Shared Function GetJsonPropertyInteger(properties As Dictionary(Of String, String), propertyName As String, defaultValue As Integer) As Integer
        If properties Is Nothing OrElse Not properties.ContainsKey(propertyName) Then
            Return defaultValue
        End If

        Dim rawValue = properties(propertyName).Trim()
        If rawValue.StartsWith("""", StringComparison.Ordinal) Then
            rawValue = UnquoteJsonString(rawValue)
        End If

        Dim parsedValue As Integer
        If Integer.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, parsedValue) Then
            Return parsedValue
        End If

        Return defaultValue
    End Function

    Private Shared Function ParseList(value As String) As List(Of String)
        Dim items = New List(Of String)()
        If String.IsNullOrWhiteSpace(value) Then
            Return items
        End If

        For Each item As String In value.Split(New String() {Environment.NewLine}, StringSplitOptions.RemoveEmptyEntries)
            Dim cleaned = item.Trim()
            If Not String.IsNullOrWhiteSpace(cleaned) AndAlso Not items.Contains(cleaned) Then
                items.Add(cleaned)
            End If
        Next

        Return items
    End Function

    Private Shared Function NormalizeUrls(urls As List(Of String)) As List(Of String)
        Dim normalized = New List(Of String)()
        If urls Is Nothing Then
            Return normalized
        End If

        For Each url As String In urls
            Dim cleaned = NormalizeDimensionsLoginUrl(url)
            If Not String.IsNullOrWhiteSpace(cleaned) AndAlso Not normalized.Contains(cleaned) Then
                normalized.Add(cleaned)
            End If
        Next

        Return normalized
    End Function

    Private Shared Function NormalizeSavedCredentials(credentials As Dictionary(Of String, SavedLoginCredential)) As Dictionary(Of String, SavedLoginCredential)
        Dim normalized = New Dictionary(Of String, SavedLoginCredential)(StringComparer.OrdinalIgnoreCase)
        If credentials Is Nothing Then
            Return normalized
        End If

        For Each item In credentials
            Dim normalizedKey = NormalizeRepositoryMappingKey(NormalizeDimensionsLoginUrl(item.Key))
            If String.IsNullOrWhiteSpace(normalizedKey) OrElse item.Value Is Nothing Then
                Continue For
            End If

            normalized(normalizedKey) = New SavedLoginCredential With {
                .Username = If(item.Value.Username, String.Empty),
                .PasswordEncrypted = If(item.Value.PasswordEncrypted, String.Empty)
            }
        Next

        Return normalized
    End Function

    Private Shared Function NormalizeSuperUsers(users As List(Of String)) As List(Of String)
        Dim normalized = New List(Of String)()
        If users Is Nothing Then
            Return normalized
        End If

        For Each username As String In users
            Dim cleaned = NormalizeSuperUserName(username)
            If Not String.IsNullOrWhiteSpace(cleaned) AndAlso Not normalized.Contains(cleaned) Then
                normalized.Add(cleaned)
            End If
        Next

        Return normalized
    End Function

    Private Shared Function NormalizeSuperUserName(username As String) As String
        Return If(username, String.Empty).Trim().ToLowerInvariant()
    End Function

    Private Shared Function ParseJsonStringArray(json As String) As List(Of String)
        Dim users = New List(Of String)()
        For Each match As Match In Regex.Matches(If(json, String.Empty), """(?<value>(?:\\.|[^""])*)""", RegexOptions.Singleline)
            Dim username = UnescapeJsonString(match.Groups("value").Value).Trim()
            If Not String.IsNullOrWhiteSpace(username) Then
                users.Add(username)
            End If
        Next

        Return users
    End Function

    Private Shared Function SerializeJsonStringArray(values As List(Of String)) As String
        Dim normalizedValues = NormalizeSuperUsers(values)
        Dim lines = New List(Of String) From {"["}

        For index As Integer = 0 To normalizedValues.Count - 1
            Dim suffix = If(index = normalizedValues.Count - 1, String.Empty, ",")
            lines.Add("  """ & EscapeJsonString(normalizedValues(index)) & """" & suffix)
        Next

        lines.Add("]")
        Return String.Join(Environment.NewLine, lines.ToArray())
    End Function
End Class

Public Class RepositoryTemplateMapping
    Public Property MasterRepositoryUrl As String
    Public Property MasterGithubToken As String
    Public Property Templates As New Dictionary(Of String, RepositoryTemplateInfo)(StringComparer.OrdinalIgnoreCase)
    Public Property DeletedTemplates As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

    Public Property ClassicRepositoryUrl As String
        Get
            Return GetRepositoryUrl("classic")
        End Get
        Set(value As String)
            SetRepositoryUrl("classic", value)
        End Set
    End Property

    Public Property ModernRepositoryUrl As String
        Get
            Return GetRepositoryUrl("modern")
        End Get
        Set(value As String)
            SetRepositoryUrl("modern", value)
        End Set
    End Property

    Public Sub SetRepositoryUrl(templateKey As String, repositoryUrl As String)
        Dim cleanedUrl = If(repositoryUrl, String.Empty).Trim()
        If Not String.IsNullOrWhiteSpace(cleanedUrl) Then
            MasterRepositoryUrl = cleanedUrl
        End If

        SetTemplateInfo(templateKey, cleanedUrl, GetOldMddName(templateKey), GetBranch(templateKey), GetGithubToken(templateKey), GetTemplateVisible(templateKey), GetDisplayName(templateKey))
    End Sub

    Public Sub SetTemplateInfo(templateKey As String, repositoryUrl As String, oldMddName As String)
        SetTemplateInfo(templateKey, repositoryUrl, oldMddName, GetBranch(templateKey), GetGithubToken(templateKey), GetTemplateVisible(templateKey), GetDisplayName(templateKey))
    End Sub

    Public Sub SetTemplateInfo(templateKey As String, repositoryUrl As String, oldMddName As String, branch As String)
        SetTemplateInfo(templateKey, repositoryUrl, oldMddName, branch, GetGithubToken(templateKey), GetTemplateVisible(templateKey), GetDisplayName(templateKey))
    End Sub

    Public Sub SetTemplateInfo(templateKey As String, repositoryUrl As String, oldMddName As String, branch As String, githubToken As String)
        SetTemplateInfo(templateKey, repositoryUrl, oldMddName, branch, githubToken, GetTemplateVisible(templateKey), GetDisplayName(templateKey))
    End Sub

    Public Sub SetTemplateInfo(templateKey As String, repositoryUrl As String, oldMddName As String, branch As String, githubToken As String, visible As Boolean, Optional displayName As String = Nothing, Optional sortOrder As Integer = -1)
        Dim cleanedKey = If(templateKey, String.Empty).Trim().ToLowerInvariant()
        Dim cleanedUrl = If(repositoryUrl, String.Empty).Trim()
        Dim cleanedDisplayName = If(displayName, String.Empty).Trim()
        Dim cleanedOldMddName = If(oldMddName, String.Empty).Trim()
        Dim cleanedBranch = If(branch, String.Empty).Trim()
        Dim cleanedGithubToken = If(githubToken, String.Empty).Trim()
        Dim cleanedSortOrder = sortOrder

        If Not String.IsNullOrWhiteSpace(cleanedGithubToken) Then
            MasterGithubToken = cleanedGithubToken
        End If

        If String.IsNullOrWhiteSpace(cleanedKey) Then
            Return
        End If

        Dim existingInfo = GetTemplateInfo(cleanedKey)
        If existingInfo IsNot Nothing AndAlso
            Not String.IsNullOrWhiteSpace(existingInfo.DisplayName) AndAlso
            Not AppSettings.IsFallbackTemplateDisplayName(cleanedKey, existingInfo.DisplayName) AndAlso
            (String.IsNullOrWhiteSpace(cleanedDisplayName) OrElse AppSettings.IsFallbackTemplateDisplayName(cleanedKey, cleanedDisplayName)) Then
            cleanedDisplayName = existingInfo.DisplayName
        End If

        If String.IsNullOrWhiteSpace(cleanedDisplayName) Then
            cleanedDisplayName = AppSettings.FormatTemplateDisplayName(cleanedKey)
        End If

        If Not String.IsNullOrWhiteSpace(cleanedUrl) AndAlso String.IsNullOrWhiteSpace(MasterRepositoryUrl) Then
            MasterRepositoryUrl = cleanedUrl
        End If

        cleanedUrl = GetMasterRepositoryUrl()

        If String.IsNullOrWhiteSpace(cleanedUrl) Then
            Return
        End If

        If DeletedTemplates IsNot Nothing Then
            DeletedTemplates.Remove(cleanedKey)
        End If

        If cleanedSortOrder <= 0 Then
            cleanedSortOrder = GetTemplateSortOrder(cleanedKey)
        End If

        If cleanedSortOrder <= 0 Then
            cleanedSortOrder = GetNextTemplateSortOrder()
        End If

        Templates(cleanedKey) = New RepositoryTemplateInfo With {
            .RepositoryUrl = cleanedUrl,
            .DisplayName = cleanedDisplayName,
            .OldMddName = cleanedOldMddName,
            .Branch = cleanedBranch,
            .GithubToken = String.Empty,
            .SortOrder = cleanedSortOrder,
            .Visible = visible
        }
    End Sub

    Public Function GetDisplayName(templateKey As String) As String
        Dim templateInfo = GetTemplateInfo(templateKey)
        If templateInfo IsNot Nothing Then
            Return templateInfo.DisplayName
        End If

        Return Nothing
    End Function

    Public Function GetRepositoryUrl(templateKey As String) As String
        Dim masterUrl = GetMasterRepositoryUrl()
        If Not String.IsNullOrWhiteSpace(masterUrl) Then
            Return masterUrl
        End If

        Dim templateInfo = GetTemplateInfo(templateKey)
        If templateInfo IsNot Nothing Then
            Return templateInfo.RepositoryUrl
        End If

        Return Nothing
    End Function

    Public Function GetMasterRepositoryUrl() As String
        If Not String.IsNullOrWhiteSpace(MasterRepositoryUrl) Then
            Return MasterRepositoryUrl.Trim()
        End If

        If Templates IsNot Nothing Then
            For Each templateKey As String In GetTemplateKeys()
                Dim templateInfo = GetTemplateInfo(templateKey)
                If templateInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(templateInfo.RepositoryUrl) Then
                    Return templateInfo.RepositoryUrl.Trim()
                End If
            Next
        End If

        Return String.Empty
    End Function

    Public Function GetOldMddName(templateKey As String) As String
        Dim templateInfo = GetTemplateInfo(templateKey)
        If templateInfo IsNot Nothing Then
            Return templateInfo.OldMddName
        End If

        Return Nothing
    End Function

    Public Function GetBranch(templateKey As String) As String
        Dim templateInfo = GetTemplateInfo(templateKey)
        If templateInfo IsNot Nothing Then
            Return templateInfo.Branch
        End If

        Return Nothing
    End Function

    Public Function GetGithubToken(templateKey As String) As String
        If Not String.IsNullOrWhiteSpace(MasterGithubToken) Then
            Return MasterGithubToken.Trim()
        End If

        Dim templateInfo = GetTemplateInfo(templateKey)
        If templateInfo IsNot Nothing Then
            Return templateInfo.GithubToken
        End If

        Return Nothing
    End Function

    Public Sub SetGithubToken(githubToken As String)
        MasterGithubToken = If(githubToken, String.Empty).Trim()
    End Sub

    Public Function GetTemplateSortOrder(templateKey As String) As Integer
        Dim templateInfo = GetTemplateInfo(templateKey)
        If templateInfo IsNot Nothing Then
            Return templateInfo.SortOrder
        End If

        Return -1
    End Function

    Public Function GetTemplateVisible(templateKey As String) As Boolean
        Dim templateInfo = GetTemplateInfo(templateKey)
        If templateInfo IsNot Nothing Then
            Return templateInfo.Visible
        End If

        Return True
    End Function

    Public Function GetTemplateInfo(templateKey As String) As RepositoryTemplateInfo
        Dim cleanedKey = If(templateKey, String.Empty).Trim().ToLowerInvariant()
        If String.IsNullOrWhiteSpace(cleanedKey) Then
            Return Nothing
        End If

        If Templates IsNot Nothing AndAlso Templates.ContainsKey(cleanedKey) Then
            Return Templates(cleanedKey)
        End If

        Return Nothing
    End Function

    Public Sub RemoveTemplate(templateKey As String)
        Dim cleanedKey = If(templateKey, String.Empty).Trim().ToLowerInvariant()
        If String.IsNullOrWhiteSpace(cleanedKey) Then
            Return
        End If

        If Templates IsNot Nothing AndAlso Templates.ContainsKey(cleanedKey) Then
            Templates.Remove(cleanedKey)
        End If

        MarkTemplateDeleted(cleanedKey)
    End Sub

    Public Sub MarkTemplateDeleted(templateKey As String)
        Dim cleanedKey = If(templateKey, String.Empty).Trim().ToLowerInvariant()
        If String.IsNullOrWhiteSpace(cleanedKey) Then
            Return
        End If

        If DeletedTemplates Is Nothing Then
            DeletedTemplates = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        End If

        DeletedTemplates.Add(cleanedKey)
    End Sub

    Public Function IsTemplateDeleted(templateKey As String) As Boolean
        Dim cleanedKey = If(templateKey, String.Empty).Trim().ToLowerInvariant()
        Return DeletedTemplates IsNot Nothing AndAlso DeletedTemplates.Contains(cleanedKey)
    End Function

    Public Function GetDeletedTemplateKeys() As List(Of String)
        If DeletedTemplates Is Nothing Then
            Return New List(Of String)()
        End If

        Return DeletedTemplates.Where(Function(templateKey) Not String.IsNullOrWhiteSpace(templateKey)).OrderBy(Function(templateKey) templateKey, StringComparer.OrdinalIgnoreCase).ToList()
    End Function

    Public Function GetTemplateKeys(Optional visibleOnly As Boolean = False) As List(Of String)
        If Templates Is Nothing Then
            Return New List(Of String)()
        End If

        Dim query = Templates.Keys.AsEnumerable()
        If visibleOnly Then
            query = query.Where(Function(key)
                                    Dim templateInfo = GetTemplateInfo(key)
                                    Return templateInfo IsNot Nothing AndAlso templateInfo.Visible
                                End Function)
        End If

        Return query.OrderBy(Function(key)
                                 Dim templateInfo = GetTemplateInfo(key)
                                 If templateInfo IsNot Nothing AndAlso templateInfo.SortOrder > 0 Then
                                     Return templateInfo.SortOrder
                                 End If

                                 Return Integer.MaxValue
                             End Function).
            ThenBy(Function(key) key, StringComparer.OrdinalIgnoreCase).
            ToList()
    End Function

    Public Sub SetTemplateOrder(templateKeys As IList(Of String))
        If Templates Is Nothing OrElse templateKeys Is Nothing Then
            Return
        End If

        For index As Integer = 0 To templateKeys.Count - 1
            Dim cleanedKey = If(templateKeys(index), String.Empty).Trim().ToLowerInvariant()
            If Templates.ContainsKey(cleanedKey) AndAlso Templates(cleanedKey) IsNot Nothing Then
                Templates(cleanedKey).SortOrder = (index + 1) * 10
            End If
        Next
    End Sub

    Private Function GetNextTemplateSortOrder() As Integer
        If Templates Is Nothing OrElse Templates.Count = 0 Then
            Return 10
        End If

        Dim maxSortOrder = Templates.Values.Where(Function(info) info IsNot Nothing).Select(Function(info) info.SortOrder).DefaultIfEmpty(0).Max()
        If maxSortOrder <= 0 Then
            Return (Templates.Count + 1) * 10
        End If

        Return maxSortOrder + 10
    End Function
End Class

Public Class RepositoryTemplateInfo
    Public Property RepositoryUrl As String
    Public Property DisplayName As String
    Public Property OldMddName As String
    Public Property Branch As String
    Public Property GithubToken As String
    Public Property SortOrder As Integer = -1
    Public Property Visible As Boolean = True
End Class

Public Class RepositoryAccessInfo
    Public Property RepositoryUrl As String
    Public Property Branch As String
    Public Property GithubToken As String
End Class

Public Class SavedLoginCredential
    Public Property Username As String
    Public Property PasswordEncrypted As String
End Class


































