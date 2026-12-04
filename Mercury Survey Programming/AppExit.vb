Imports System
Imports System.Collections.Generic
Imports System.Windows.Forms

Public NotInheritable Class AppExit
    Private Shared _isQuitting As Boolean

    Private Sub New()
    End Sub

    Public Shared Sub Quit(owner As Form)
        If _isQuitting Then
            Return
        End If

        _isQuitting = True
        AppLogger.Info("Exit requested from " & If(owner?.Text, "form") & ".")

        Try
            Dim openForms = New List(Of Form)()
            For Each form As Form In Application.OpenForms
                openForms.Add(form)
            Next

            For Each form As Form In openForms
                Try
                    If Not form.IsDisposed Then
                        form.DialogResult = DialogResult.Cancel
                        form.Close()
                    End If
                Catch ex As Exception
                    AppLogger.Error("Could not close form during exit: " & If(form?.Text, "form"), ex)
                End Try
            Next

            Application.ExitThread()
        Finally
            AppLogger.Info("Application process exiting.")
            AppSettings.DeleteTransientRepositoryJsonCaches()
            Environment.Exit(0)
        End Try
    End Sub
End Class


