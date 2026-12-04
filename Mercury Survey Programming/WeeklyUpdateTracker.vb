Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Text.RegularExpressions
Imports System.Xml.Linq

Public NotInheritable Class WeeklyUpdateTracker
    Private Const WeeklyUpdateFolderName As String = "weekly update"
    Private Const AllSheetName As String = "All"
    Private Const DefaultStatus As String = "IN PROGRAMMING"

    Private Shared ReadOnly Headers As String() = {"SR No", "PROJECT NAME", "STATUS", "DATE"}

    Private Sub New()
    End Sub

    Public Shared Sub TrackCreatedProject(saveRoot As String, projectName As String, createdDate As DateTime)
        If String.IsNullOrWhiteSpace(saveRoot) OrElse String.IsNullOrWhiteSpace(projectName) Then
            Return
        End If

        Dim weeklyRoot = System.IO.Path.Combine(System.IO.Path.GetFullPath(saveRoot.Trim()), WeeklyUpdateFolderName)
        Dim yearFolder = System.IO.Path.Combine(weeklyRoot, createdDate.Year.ToString(CultureInfo.InvariantCulture))
        Directory.CreateDirectory(yearFolder)

        Dim monthlyWorkbookPath = ResolveMonthlyWorkbookPath(yearFolder, createdDate)
        Dim workbook = SimpleWorkbook.LoadOrCreate(monthlyWorkbookPath)
        Dim weeklySheetName = GetWeeklySheetName(createdDate)
        Dim weeklySheet = workbook.EnsureSheet(weeklySheetName)
        EnsureHeader(weeklySheet)

        Dim projectKey = projectName.Trim()
        If Not SheetContainsProject(weeklySheet, projectKey) Then
            weeklySheet.Rows.Add(New List(Of String) From {
                GetNextSerialNumber(weeklySheet).ToString(CultureInfo.InvariantCulture),
                projectKey,
                DefaultStatus,
                GetExcelDateSerial(createdDate).ToString(CultureInfo.InvariantCulture)
            })
        End If

        Dim allSheet = workbook.EnsureSheet(AllSheetName)
        allSheet.Rows.Clear()
        EnsureHeader(allSheet)
        For Each row In CollectYearRows(yearFolder, monthlyWorkbookPath, workbook)
            If Not SheetContainsProject(allSheet, row.ProjectName) Then
                allSheet.Rows.Add(New List(Of String) From {
                    GetNextSerialNumber(allSheet).ToString(CultureInfo.InvariantCulture),
                    row.ProjectName,
                    row.Status,
                    row.DateValue
                })
            End If
        Next

        workbook.Save(monthlyWorkbookPath)
        AppLogger.Info("Weekly update recorded for project " & projectKey & " in " & monthlyWorkbookPath & " / " & weeklySheetName)
    End Sub

    Private Shared Function ResolveMonthlyWorkbookPath(yearFolder As String, createdDate As DateTime) As String
        Dim monthNumber = createdDate.Month
        Dim monthName = createdDate.ToString("MMMM", CultureInfo.InvariantCulture)
        Dim monthAbbreviation = createdDate.ToString("MMM", CultureInfo.InvariantCulture)

        For Each filePath In Directory.GetFiles(yearFolder, "*.xlsx", SearchOption.TopDirectoryOnly)
            Dim fileName = System.IO.Path.GetFileNameWithoutExtension(filePath)
            Dim normalized = NormalizeName(fileName)
            If normalized.StartsWith(monthNumber.ToString(CultureInfo.InvariantCulture) & " ", StringComparison.OrdinalIgnoreCase) OrElse
               normalized.StartsWith(monthNumber.ToString(CultureInfo.InvariantCulture) & ".", StringComparison.OrdinalIgnoreCase) OrElse
               normalized.Contains(NormalizeName(monthName)) OrElse
               normalized.Contains(NormalizeName(monthAbbreviation)) Then
                Return filePath
            End If
        Next

        Dim defaultFileName = monthNumber.ToString(CultureInfo.InvariantCulture) & ". " & monthName & "_" & createdDate.Year.ToString(CultureInfo.InvariantCulture) & ".xlsx"
        Return System.IO.Path.Combine(yearFolder, defaultFileName)
    End Function

    Private Shared Function GetWeeklySheetName(value As DateTime) As String
        Dim startOfWeek = value.Date.AddDays(-CInt((CInt(value.DayOfWeek) + 6) Mod 7))
        Dim endOfWeek = startOfWeek.AddDays(6)
        Dim name = startOfWeek.ToString("d MMM yy", CultureInfo.InvariantCulture) & " to " & endOfWeek.ToString("d MMM yy", CultureInfo.InvariantCulture)
        Return CleanSheetName(name)
    End Function

    Private Shared Function CleanSheetName(value As String) As String
        Dim cleaned = Regex.Replace(If(value, String.Empty).Trim(), "[\\/\?\*\[\]:]", "-")
        If String.IsNullOrWhiteSpace(cleaned) Then
            cleaned = "Sheet"
        End If

        If cleaned.Length > 31 Then
            cleaned = cleaned.Substring(0, 31).Trim()
        End If

        Return cleaned
    End Function

    Private Shared Function NormalizeName(value As String) As String
        Return Regex.Replace(If(value, String.Empty).ToLowerInvariant(), "[^a-z0-9]+", " ").Trim()
    End Function

    Private Shared Sub EnsureHeader(sheet As WorkbookSheet)
        If sheet.Rows.Count = 0 Then
            sheet.Rows.Add(New List(Of String)(Headers))
            Return
        End If

        For columnIndex = 0 To Headers.Length - 1
            While sheet.Rows(0).Count <= columnIndex
                sheet.Rows(0).Add(String.Empty)
            End While

            If String.IsNullOrWhiteSpace(sheet.Rows(0)(columnIndex)) Then
                sheet.Rows(0)(columnIndex) = Headers(columnIndex)
            End If
        Next
    End Sub

    Private Shared Function SheetContainsProject(sheet As WorkbookSheet, projectName As String) As Boolean
        For rowIndex = 1 To sheet.Rows.Count - 1
            Dim row = sheet.Rows(rowIndex)
            If row.Count > 1 AndAlso String.Equals(row(1).Trim(), projectName.Trim(), StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If
        Next

        Return False
    End Function

    Private Shared Function GetNextSerialNumber(sheet As WorkbookSheet) As Integer
        Dim maxValue = 0
        For rowIndex = 1 To sheet.Rows.Count - 1
            Dim row = sheet.Rows(rowIndex)
            Dim parsed As Integer
            If row.Count > 0 AndAlso Integer.TryParse(row(0), parsed) Then
                maxValue = Math.Max(maxValue, parsed)
            End If
        Next

        Return maxValue + 1
    End Function

    Private Shared Function GetExcelDateSerial(value As DateTime) As Integer
        Return CInt(Math.Floor((value.Date - New DateTime(1899, 12, 30)).TotalDays))
    End Function

    Private Shared Function CollectYearRows(yearFolder As String, currentWorkbookPath As String, currentWorkbook As SimpleWorkbook) As List(Of ProjectRow)
        Dim rows = New List(Of ProjectRow)()

        For Each filePath In Directory.GetFiles(yearFolder, "*.xlsx", SearchOption.TopDirectoryOnly).OrderBy(Function(path) path, StringComparer.OrdinalIgnoreCase)
            If String.Equals(System.IO.Path.GetFullPath(filePath), System.IO.Path.GetFullPath(currentWorkbookPath), StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            Try
                rows.AddRange(ExtractProjectRows(SimpleWorkbook.LoadOrCreate(filePath)))
            Catch ex As Exception
                AppLogger.Error("Could not read weekly update workbook while rebuilding All sheet: " & filePath, ex)
            End Try
        Next

        rows.AddRange(ExtractProjectRows(currentWorkbook))
        Return rows
    End Function

    Private Shared Function ExtractProjectRows(workbook As SimpleWorkbook) As IEnumerable(Of ProjectRow)
        Dim rows = New List(Of ProjectRow)()
        For Each sheet In workbook.Sheets
            If String.Equals(sheet.Name, AllSheetName, StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            For rowIndex = 1 To sheet.Rows.Count - 1
                Dim row = sheet.Rows(rowIndex)
                If row.Count <= 1 OrElse String.IsNullOrWhiteSpace(row(1)) Then
                    Continue For
                End If

                rows.Add(New ProjectRow With {
                    .ProjectName = row(1).Trim(),
                    .Status = If(row.Count > 2 AndAlso Not String.IsNullOrWhiteSpace(row(2)), row(2).Trim(), DefaultStatus),
                    .DateValue = If(row.Count > 3, row(3).Trim(), String.Empty)
                })
            Next
        Next

        Return rows
    End Function

    Private Class ProjectRow
        Public Property ProjectName As String
        Public Property Status As String
        Public Property DateValue As String
    End Class

    Private Class WorkbookSheet
        Public Property Name As String
        Public Property Rows As New List(Of List(Of String))()
    End Class

    Private Class SimpleWorkbook
        Private Shared ReadOnly SpreadsheetNs As XNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main"
        Private Shared ReadOnly RelationshipNs As XNamespace = "http://schemas.openxmlformats.org/officeDocument/2006/relationships"
        Private Shared ReadOnly PackageRelationshipNs As XNamespace = "http://schemas.openxmlformats.org/package/2006/relationships"
        Private Shared ReadOnly ContentTypeNs As XNamespace = "http://schemas.openxmlformats.org/package/2006/content-types"

        Public Property Sheets As New List(Of WorkbookSheet)()

        Public Shared Function LoadOrCreate(path As String) As SimpleWorkbook
            If Not File.Exists(path) Then
                Return New SimpleWorkbook()
            End If

            Dim workbook = New SimpleWorkbook()
            Using archive = ZipFile.OpenRead(path)
                Dim workbookEntry = archive.GetEntry("xl/workbook.xml")
                Dim relsEntry = archive.GetEntry("xl/_rels/workbook.xml.rels")
                If workbookEntry Is Nothing OrElse relsEntry Is Nothing Then
                    Return workbook
                End If

                Dim sharedStrings = LoadSharedStrings(archive)
                Dim relationshipTargets = LoadWorkbookRelationships(relsEntry)
                Dim workbookDocument = LoadXml(workbookEntry)
                Dim sheetsElement = workbookDocument.Root.Element(SpreadsheetNs + "sheets")
                If sheetsElement Is Nothing Then
                    Return workbook
                End If

                For Each sheetElement In sheetsElement.Elements(SpreadsheetNs + "sheet")
                    Dim sheetName = CStr(sheetElement.Attribute("name"))
                    Dim relationshipId = CStr(sheetElement.Attribute(RelationshipNs + "id"))
                    If String.IsNullOrWhiteSpace(sheetName) OrElse String.IsNullOrWhiteSpace(relationshipId) OrElse Not relationshipTargets.ContainsKey(relationshipId) Then
                        Continue For
                    End If

                    Dim target = relationshipTargets(relationshipId).Replace("\", "/").TrimStart("/"c)
                    If Not target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase) Then
                        target = "xl/" & target.TrimStart("/"c)
                    End If

                    Dim sheetEntry = archive.GetEntry(target)
                    If sheetEntry Is Nothing Then
                        Continue For
                    End If

                    workbook.Sheets.Add(New WorkbookSheet With {
                        .Name = sheetName,
                        .Rows = LoadSheetRows(sheetEntry, sharedStrings)
                    })
                Next
            End Using

            Return workbook
        End Function

        Public Function EnsureSheet(sheetName As String) As WorkbookSheet
            Dim cleanedName = CleanSheetName(sheetName)
            Dim existing = Sheets.FirstOrDefault(Function(sheet) String.Equals(sheet.Name, cleanedName, StringComparison.OrdinalIgnoreCase))
            If existing IsNot Nothing Then
                Return existing
            End If

            Dim created = New WorkbookSheet With {.Name = cleanedName}
            Sheets.Add(created)
            Return created
        End Function

        Public Sub Save(path As String)
            Dim targetDirectory = System.IO.Path.GetDirectoryName(path)
            If Not String.IsNullOrWhiteSpace(targetDirectory) Then
                Directory.CreateDirectory(targetDirectory)
            End If

            Dim tempPath = path & ".tmp" & Guid.NewGuid().ToString("N")
            If File.Exists(tempPath) Then
                File.Delete(tempPath)
            End If

            Using archive = ZipFile.Open(tempPath, ZipArchiveMode.Create)
                AddTextEntry(archive, "[Content_Types].xml", BuildContentTypesXml())
                AddTextEntry(archive, "_rels/.rels", BuildRootRelationshipsXml())
                AddTextEntry(archive, "xl/workbook.xml", BuildWorkbookXml())
                AddTextEntry(archive, "xl/_rels/workbook.xml.rels", BuildWorkbookRelationshipsXml())
                AddTextEntry(archive, "xl/styles.xml", BuildStylesXml())

                For index = 0 To Sheets.Count - 1
                    AddTextEntry(archive, "xl/worksheets/sheet" & (index + 1).ToString(CultureInfo.InvariantCulture) & ".xml", BuildWorksheetXml(Sheets(index)))
                Next
            End Using

            If File.Exists(path) Then
                File.Delete(path)
            End If
            File.Move(tempPath, path)
        End Sub

        Private Shared Function LoadSharedStrings(archive As ZipArchive) As List(Of String)
            Dim values = New List(Of String)()
            Dim entry = archive.GetEntry("xl/sharedStrings.xml")
            If entry Is Nothing Then
                Return values
            End If

            Dim document = LoadXml(entry)
            For Each item In document.Descendants(SpreadsheetNs + "si")
                values.Add(String.Concat(item.Descendants(SpreadsheetNs + "t").Select(Function(textElement) CStr(textElement))))
            Next

            Return values
        End Function

        Private Shared Function LoadWorkbookRelationships(entry As ZipArchiveEntry) As Dictionary(Of String, String)
            Dim values = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Dim document = LoadXml(entry)
            For Each relationship In document.Root.Elements(PackageRelationshipNs + "Relationship")
                Dim id = CStr(relationship.Attribute("Id"))
                Dim target = CStr(relationship.Attribute("Target"))
                If Not String.IsNullOrWhiteSpace(id) AndAlso Not String.IsNullOrWhiteSpace(target) Then
                    values(id) = target
                End If
            Next

            Return values
        End Function

        Private Shared Function LoadSheetRows(entry As ZipArchiveEntry, sharedStrings As List(Of String)) As List(Of List(Of String))
            Dim rows = New List(Of List(Of String))()
            Dim document = LoadXml(entry)
            Dim sheetData = document.Root.Element(SpreadsheetNs + "sheetData")
            If sheetData Is Nothing Then
                Return rows
            End If

            For Each rowElement In sheetData.Elements(SpreadsheetNs + "row")
                Dim row = New List(Of String)()
                Dim nextColumnIndex = 1
                For Each cellElement In rowElement.Elements(SpreadsheetNs + "c")
                    Dim cellReference = CStr(cellElement.Attribute("r"))
                    Dim columnIndex = GetColumnIndex(cellReference)
                    If columnIndex > 0 Then
                        While nextColumnIndex < columnIndex
                            row.Add(String.Empty)
                            nextColumnIndex += 1
                        End While
                    End If

                    row.Add(GetCellValue(cellElement, sharedStrings))
                    nextColumnIndex += 1
                Next

                rows.Add(row)
            Next

            Return rows
        End Function

        Private Shared Function GetCellValue(cellElement As XElement, sharedStrings As List(Of String)) As String
            Dim cellType = CStr(cellElement.Attribute("t"))
            If String.Equals(cellType, "inlineStr", StringComparison.OrdinalIgnoreCase) Then
                Dim textElement = cellElement.Element(SpreadsheetNs + "is")?.Element(SpreadsheetNs + "t")
                Return If(textElement Is Nothing, String.Empty, CStr(textElement))
            End If

            Dim valueElement = cellElement.Element(SpreadsheetNs + "v")
            If valueElement Is Nothing Then
                Return String.Empty
            End If

            Dim rawValue = CStr(valueElement)
            If String.Equals(cellType, "s", StringComparison.OrdinalIgnoreCase) Then
                Dim sharedIndex As Integer
                If Integer.TryParse(rawValue, sharedIndex) AndAlso sharedIndex >= 0 AndAlso sharedIndex < sharedStrings.Count Then
                    Return sharedStrings(sharedIndex)
                End If
            End If

            Return rawValue
        End Function

        Private Shared Function GetColumnIndex(cellReference As String) As Integer
            If String.IsNullOrWhiteSpace(cellReference) Then
                Return 0
            End If

            Dim columnLetters = New String(cellReference.TakeWhile(Function(character) Char.IsLetter(character)).ToArray()).ToUpperInvariant()
            Dim columnIndex = 0
            For Each character In columnLetters
                columnIndex = (columnIndex * 26) + (Convert.ToInt32(character) - Convert.ToInt32("A"c) + 1)
            Next

            Return columnIndex
        End Function

        Private Function BuildWorkbookXml() As String
            Dim sheetsElement = New XElement(SpreadsheetNs + "sheets")
            For index = 0 To Sheets.Count - 1
                sheetsElement.Add(New XElement(SpreadsheetNs + "sheet",
                    New XAttribute("name", Sheets(index).Name),
                    New XAttribute("sheetId", (index + 1).ToString(CultureInfo.InvariantCulture)),
                    New XAttribute(RelationshipNs + "id", "rId" & (index + 1).ToString(CultureInfo.InvariantCulture))))
            Next

            Return New XDocument(
                New XDeclaration("1.0", "UTF-8", "yes"),
                New XElement(SpreadsheetNs + "workbook",
                    New XAttribute(XNamespace.Xmlns + "r", RelationshipNs),
                    sheetsElement)).ToString(SaveOptions.DisableFormatting)
        End Function

        Private Function BuildWorkbookRelationshipsXml() As String
            Dim root = New XElement(PackageRelationshipNs + "Relationships")
            For index = 0 To Sheets.Count - 1
                root.Add(New XElement(PackageRelationshipNs + "Relationship",
                    New XAttribute("Id", "rId" & (index + 1).ToString(CultureInfo.InvariantCulture)),
                    New XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                    New XAttribute("Target", "worksheets/sheet" & (index + 1).ToString(CultureInfo.InvariantCulture) & ".xml")))
            Next

            root.Add(New XElement(PackageRelationshipNs + "Relationship",
                New XAttribute("Id", "rIdStyles"),
                New XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"),
                New XAttribute("Target", "styles.xml")))

            Return New XDocument(New XDeclaration("1.0", "UTF-8", "yes"), root).ToString(SaveOptions.DisableFormatting)
        End Function

        Private Function BuildContentTypesXml() As String
            Dim root = New XElement(ContentTypeNs + "Types",
                New XElement(ContentTypeNs + "Default", New XAttribute("Extension", "rels"), New XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                New XElement(ContentTypeNs + "Default", New XAttribute("Extension", "xml"), New XAttribute("ContentType", "application/xml")),
                New XElement(ContentTypeNs + "Override", New XAttribute("PartName", "/xl/workbook.xml"), New XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                New XElement(ContentTypeNs + "Override", New XAttribute("PartName", "/xl/styles.xml"), New XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")))

            For index = 0 To Sheets.Count - 1
                root.Add(New XElement(ContentTypeNs + "Override",
                    New XAttribute("PartName", "/xl/worksheets/sheet" & (index + 1).ToString(CultureInfo.InvariantCulture) & ".xml"),
                    New XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")))
            Next

            Return New XDocument(New XDeclaration("1.0", "UTF-8", "yes"), root).ToString(SaveOptions.DisableFormatting)
        End Function

        Private Shared Function BuildRootRelationshipsXml() As String
            Return New XDocument(New XDeclaration("1.0", "UTF-8", "yes"),
                New XElement(PackageRelationshipNs + "Relationships",
                    New XElement(PackageRelationshipNs + "Relationship",
                        New XAttribute("Id", "rId1"),
                        New XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                        New XAttribute("Target", "xl/workbook.xml")))).ToString(SaveOptions.DisableFormatting)
        End Function

        Private Shared Function BuildStylesXml() As String
            Return New XDocument(New XDeclaration("1.0", "UTF-8", "yes"),
                New XElement(SpreadsheetNs + "styleSheet",
                    New XElement(SpreadsheetNs + "fonts", New XAttribute("count", "1"), New XElement(SpreadsheetNs + "font", New XElement(SpreadsheetNs + "sz", New XAttribute("val", "11")), New XElement(SpreadsheetNs + "name", New XAttribute("val", "Calibri")))),
                    New XElement(SpreadsheetNs + "fills", New XAttribute("count", "1"), New XElement(SpreadsheetNs + "fill", New XElement(SpreadsheetNs + "patternFill", New XAttribute("patternType", "none")))),
                    New XElement(SpreadsheetNs + "borders", New XAttribute("count", "1"), New XElement(SpreadsheetNs + "border")),
                    New XElement(SpreadsheetNs + "cellStyleXfs", New XAttribute("count", "1"), New XElement(SpreadsheetNs + "xf", New XAttribute("numFmtId", "0"), New XAttribute("fontId", "0"), New XAttribute("fillId", "0"), New XAttribute("borderId", "0"))),
                    New XElement(SpreadsheetNs + "cellXfs", New XAttribute("count", "2"),
                        New XElement(SpreadsheetNs + "xf", New XAttribute("numFmtId", "0"), New XAttribute("fontId", "0"), New XAttribute("fillId", "0"), New XAttribute("borderId", "0"), New XAttribute("xfId", "0")),
                        New XElement(SpreadsheetNs + "xf", New XAttribute("numFmtId", "14"), New XAttribute("fontId", "0"), New XAttribute("fillId", "0"), New XAttribute("borderId", "0"), New XAttribute("xfId", "0"), New XAttribute("applyNumberFormat", "1"))))).ToString(SaveOptions.DisableFormatting)
        End Function

        Private Shared Function BuildWorksheetXml(sheet As WorkbookSheet) As String
            Dim sheetData = New XElement(SpreadsheetNs + "sheetData")
            For rowIndex = 0 To sheet.Rows.Count - 1
                Dim rowElement = New XElement(SpreadsheetNs + "row", New XAttribute("r", (rowIndex + 1).ToString(CultureInfo.InvariantCulture)))
                Dim row = sheet.Rows(rowIndex)
                For columnIndex = 0 To row.Count - 1
                    rowElement.Add(BuildCell(row(columnIndex), columnIndex + 1, rowIndex + 1))
                Next

                sheetData.Add(rowElement)
            Next

            Return New XDocument(New XDeclaration("1.0", "UTF-8", "yes"),
                New XElement(SpreadsheetNs + "worksheet", sheetData)).ToString(SaveOptions.DisableFormatting)
        End Function

        Private Shared Function BuildCell(value As String, columnIndex As Integer, rowIndex As Integer) As XElement
            Dim reference = GetCellReference(columnIndex, rowIndex)
            Dim cleanedValue = If(value, String.Empty)
            Dim numericValue As Double
            If Double.TryParse(cleanedValue, NumberStyles.Any, CultureInfo.InvariantCulture, numericValue) Then
                Dim cellElement = New XElement(SpreadsheetNs + "c",
                    New XAttribute("r", reference),
                    New XElement(SpreadsheetNs + "v", cleanedValue))

                If columnIndex = 4 AndAlso rowIndex > 1 Then
                    cellElement.SetAttributeValue("s", "1")
                End If

                Return cellElement
            End If

            Return New XElement(SpreadsheetNs + "c",
                New XAttribute("r", reference),
                New XAttribute("t", "inlineStr"),
                New XElement(SpreadsheetNs + "is", New XElement(SpreadsheetNs + "t", cleanedValue)))
        End Function

        Private Shared Function GetCellReference(columnIndex As Integer, rowIndex As Integer) As String
            Dim dividend = columnIndex
            Dim columnName = String.Empty
            While dividend > 0
                Dim modulo = (dividend - 1) Mod 26
                columnName = Convert.ToChar(Convert.ToInt32("A"c) + modulo) & columnName
                dividend = (dividend - modulo) \ 26
            End While

            Return columnName & rowIndex.ToString(CultureInfo.InvariantCulture)
        End Function

        Private Shared Sub AddTextEntry(archive As ZipArchive, entryName As String, content As String)
            Dim entry = archive.CreateEntry(entryName, CompressionLevel.Optimal)
            Using writer = New StreamWriter(entry.Open())
                writer.Write(content)
            End Using
        End Sub

        Private Shared Function LoadXml(entry As ZipArchiveEntry) As XDocument
            Using stream = entry.Open()
                Return XDocument.Load(stream)
            End Using
        End Function
    End Class
End Class



