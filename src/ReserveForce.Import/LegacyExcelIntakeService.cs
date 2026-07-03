using System.Globalization;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class LegacyExcelIntakeService(ReserveForceDbContext dbContext)
{
    public LegacyExcelAnalysis Analyze(string workbookPath, string? sheetName = null)
    {
        using var workbook = new XLWorkbook(workbookPath);
        var sheets = workbook.Worksheets
            .Where(sheet => sheet.Visibility == XLWorksheetVisibility.Visible)
            .Select(sheet => sheet.Name)
            .ToArray();
        if (sheets.Length == 0)
        {
            throw new InvalidDataException("Workbook has no visible sheets.");
        }

        var selectedSheet = string.IsNullOrWhiteSpace(sheetName) || !sheets.Contains(sheetName)
            ? sheets[0]
            : sheetName;
        var sheet = workbook.Worksheet(selectedSheet);
        var headerRow = DetectHeaderRow(sheet);
        var headers = ReadHeaders(sheet, headerRow);
        var suggestions = SuggestMapping(headers);
        return new LegacyExcelAnalysis(sheets, selectedSheet, headerRow, headers, suggestions);
    }

    public IReadOnlyList<LegacyExcelDraftRow> ReadRows(string workbookPath, LegacyExcelMapping mapping)
    {
        using var workbook = new XLWorkbook(workbookPath);
        var sheet = workbook.Worksheet(mapping.SheetName);
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? mapping.HeaderRow;
        var rows = new List<LegacyExcelDraftRow>();
        for (var rowNumber = mapping.HeaderRow + 1; rowNumber <= lastRow; rowNumber++)
        {
            var fullName = ReadMapped(sheet, rowNumber, mapping.FullNameColumn);
            if (fullName is null)
            {
                continue;
            }

            var stt = ReadMapped(sheet, rowNumber, mapping.SttColumn);
            var citizenId = ReadMapped(sheet, rowNumber, mapping.CitizenIdColumn);
            var birth = ReadMapped(sheet, rowNumber, mapping.BirthColumn);
            var currentAddress = ReadMapped(sheet, rowNumber, mapping.CurrentAddressColumn);
            var phone = ReadMapped(sheet, rowNumber, mapping.PhoneColumn);
            var rank = ReadMapped(sheet, rowNumber, mapping.RankColumn);
            var title = ReadMapped(sheet, rowNumber, mapping.TitleColumn);
            var formerUnit = ReadMapped(sheet, rowNumber, mapping.FormerUnitColumn);
            if (stt is null && (!LooksLikePersonName(fullName) || AllNull(citizenId, birth, currentAddress, phone, rank, title, formerUnit)))
            {
                continue;
            }

            rows.Add(new LegacyExcelDraftRow(
                rowNumber,
                stt,
                fullName,
                citizenId,
                birth,
                currentAddress,
                phone,
                rank,
                title,
                formerUnit,
                ReadLegacyCells(sheet, rowNumber, mapping)));
        }

        return rows;
    }

    public async Task<ImportBatch> StageAsync(
        string workbookPath,
        string sheetName,
        IEnumerable<LegacyExcelDraftRow> draftRows,
        CancellationToken cancellationToken = default)
    {
        var batch = new ImportBatch
        {
            SourceType = "LEGACY_EXCEL",
            Status = "PENDING"
        };
        dbContext.ImportBatches.Add(batch);

        foreach (var row in draftRows)
        {
            batch.Rows.Add(new ImportRow
            {
                ImportBatchId = batch.Id,
                SheetName = "1.Thông tin chung",
                RowNumber = row.RowNumber,
                Stt = Clean(row.Stt),
                CitizenIdNormalized = QuanNhan.NormalizeCitizenId(row.CitizenId),
                RawJson = BuildRawJson(workbookPath, sheetName, row)
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await new StagedCccdQualityScanner(dbContext).ScanAsync(batch.Id, cancellationToken);
        await new LegacySoftDuplicateDetector(dbContext).DetectAsync(batch.Id, cancellationToken);
        await new ImportBatchSummaryRefresher(dbContext).RefreshAsync(batch.Id, cancellationToken);
        return batch;
    }

    private static int DetectHeaderRow(IXLWorksheet sheet)
    {
        var bestRow = 1;
        var bestScore = -1;
        var lastRow = Math.Min(sheet.LastRowUsed()?.RowNumber() ?? 1, 30);
        var lastColumn = Math.Min(sheet.LastColumnUsed()?.ColumnNumber() ?? 1, 80);
        for (var row = 1; row <= lastRow; row++)
        {
            var labels = Enumerable.Range(1, lastColumn)
                .Select(column => Clean(sheet.Cell(row, column).GetString()))
                .Where(value => value is not null)
                .Select(NormalizeLabel)
                .ToArray();
            var score = labels.Count(label =>
                label.Contains("ho va ten", StringComparison.Ordinal) ||
                label.Contains("cccd", StringComparison.Ordinal) ||
                label.Contains("cmnd", StringComparison.Ordinal) ||
                label.Contains("nam sinh", StringComparison.Ordinal) ||
                label.Contains("dia chi", StringComparison.Ordinal) ||
                label.Contains("cap bac", StringComparison.Ordinal) ||
                label.Contains("so dien thoai", StringComparison.Ordinal));
            if (score > bestScore)
            {
                bestScore = score;
                bestRow = row;
            }
        }

        return bestRow;
    }

    private static IReadOnlyList<LegacyExcelColumn> ReadHeaders(IXLWorksheet sheet, int headerRow)
    {
        var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var headers = new List<LegacyExcelColumn>();
        for (var column = 1; column <= lastColumn; column++)
        {
            var label = Clean(sheet.Cell(headerRow, column).GetString());
            if (label is not null)
            {
                headers.Add(new LegacyExcelColumn(column, sheet.Column(column).ColumnLetter(), label));
            }
        }

        return headers;
    }

    private static LegacyExcelMappingSuggestion SuggestMapping(IReadOnlyList<LegacyExcelColumn> headers)
    {
        return new LegacyExcelMappingSuggestion(
            Find(headers, "tt", "stt"),
            Find(headers, "ho va ten", "ho ten", "ten"),
            Find(headers, "cccd", "can cuoc", "cmnd", "so dinh danh"),
            Find(headers, "nam sinh", "ngay sinh"),
            Find(headers, "dia chi sau", "dia chi hien", "noi o", "cu tru"),
            Find(headers, "so dien thoai", "dien thoai", "sdt"),
            Find(headers, "cap bac", "quan ham"),
            Find(headers, "chuc vu"),
            Find(headers, "don vi truoc", "don vi cu"));
    }

    private static int? Find(IReadOnlyList<LegacyExcelColumn> headers, params string[] needles)
    {
        return headers
            .Select(header => new { header.ColumnNumber, Label = NormalizeLabel(header.Header) })
            .FirstOrDefault(header => needles.Any(needle => header.Label.Contains(needle, StringComparison.Ordinal)))
            ?.ColumnNumber;
    }

    private static IReadOnlyList<LegacyExcelCell> ReadLegacyCells(IXLWorksheet sheet, int rowNumber, LegacyExcelMapping mapping)
    {
        var headerRow = mapping.HeaderRow;
        var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var cells = new List<LegacyExcelCell>();
        for (var column = 1; column <= lastColumn; column++)
        {
            var header = Clean(sheet.Cell(headerRow, column).GetString());
            if (header is null)
            {
                continue;
            }

            cells.Add(new LegacyExcelCell(
                column,
                sheet.Column(column).ColumnLetter(),
                header,
                MappedFieldName(mapping, column),
                Clean(sheet.Cell(rowNumber, column).GetString())));
        }

        return cells;
    }

    private static string? ReadMapped(IXLWorksheet sheet, int rowNumber, int? column)
    {
        return column is null ? null : Clean(sheet.Cell(rowNumber, column.Value).GetString());
    }

    private static string BuildRawJson(string workbookPath, string sheetName, LegacyExcelDraftRow row)
    {
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["source_type"] = "LEGACY_EXCEL",
            ["source_file"] = Path.GetFileName(workbookPath),
            ["source_sheet"] = sheetName,
            ["row_number"] = row.RowNumber,
            ["stt"] = row.Stt,
            ["citizen_id_raw"] = Clean(row.CitizenId),
            ["full_name_raw"] = Clean(row.FullName),
            ["legacy_birth_raw"] = Clean(row.Birth),
            ["legacy_current_address_raw"] = Clean(row.CurrentAddress),
            ["legacy_phone_raw"] = Clean(row.Phone),
            ["legacy_rank_raw"] = Clean(row.Rank),
            ["legacy_title_raw"] = Clean(row.Title),
            ["legacy_former_unit_raw"] = Clean(row.FormerUnit),
            ["sheet1_cells"] = new object?[]
            {
                new { column_number = 2, column_letter = "B", header = "CCCD", row6 = "CCCD", row7 = "", is_required = false, is_hidden = false, value = Clean(row.CitizenId) },
                new { column_number = 5, column_letter = "E", header = "Ngày tháng năm sinh", row6 = "Ngày tháng năm sinh", row7 = "", is_required = false, is_hidden = false, value = Clean(row.Birth) },
                new { column_number = 6, column_letter = "F", header = "Họ và tên", row6 = "Họ và tên", row7 = "", is_required = true, is_hidden = false, value = Clean(row.FullName) },
                new { column_number = 32, column_letter = "AF", header = "Nơi ở hiện tại / Chi tiết", row6 = "Nơi ở hiện tại", row7 = "Chi tiết", is_required = false, is_hidden = false, value = Clean(row.CurrentAddress) },
                new { column_number = 45, column_letter = "AS", header = "Cấp bậc trước khi xuất ngũ", row6 = "Cấp bậc trước khi xuất ngũ", row7 = "", is_required = false, is_hidden = false, value = Clean(row.Rank) },
                new { column_number = 47, column_letter = "AU", header = "Chức vụ trước khi xuất ngũ", row6 = "Chức vụ trước khi xuất ngũ", row7 = "", is_required = false, is_hidden = false, value = Clean(row.Title) },
                new { column_number = 49, column_letter = "AW", header = "Đơn vị trước khi xuất ngũ", row6 = "Đơn vị trước khi xuất ngũ", row7 = "", is_required = false, is_hidden = false, value = Clean(row.FormerUnit) }
            },
            ["legacy_cells"] = row.Cells.Select(cell => new
            {
                column_number = cell.ColumnNumber,
                column_letter = cell.ColumnLetter,
                header = cell.Header,
                mapped_field = cell.MappedField,
                value = Clean(cell.Value)
            }).ToArray()
        });
    }

    private static string? MappedFieldName(LegacyExcelMapping mapping, int column)
    {
        if (mapping.SttColumn == column) return "stt";
        if (mapping.FullNameColumn == column) return "full_name";
        if (mapping.CitizenIdColumn == column) return "citizen_id";
        if (mapping.BirthColumn == column) return "birth";
        if (mapping.CurrentAddressColumn == column) return "current_address";
        if (mapping.PhoneColumn == column) return "phone";
        if (mapping.RankColumn == column) return "rank";
        if (mapping.TitleColumn == column) return "title";
        if (mapping.FormerUnitColumn == column) return "former_unit";
        return null;
    }

    private static bool LooksLikePersonName(string value)
    {
        var normalized = NormalizeLabel(value);
        return normalized.Contains(' ') &&
               !normalized.Contains("danh sach", StringComparison.Ordinal) &&
               !normalized.Contains("cap uy", StringComparison.Ordinal) &&
               !normalized.Contains("dai ta", StringComparison.Ordinal) &&
               !normalized.Contains("thuong ta", StringComparison.Ordinal) &&
               !normalized.Contains("trung ta", StringComparison.Ordinal) &&
               !normalized.Contains("thieu ta", StringComparison.Ordinal);
    }

    private static bool AllNull(params string?[] values)
    {
        return values.All(string.IsNullOrWhiteSpace);
    }

    internal static string NormalizeForMatch(string? value)
    {
        var normalized = NormalizeLabel(value);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            builder.Append(char.IsLetterOrDigit(c) || char.IsWhiteSpace(c) ? c : ' ');
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string NormalizeLabel(string? value)
    {
        var normalized = (value ?? string.Empty).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC).Replace('đ', 'd');
    }

    private static string? Clean(string? value)
    {
        var clean = (value ?? string.Empty).Trim();
        return clean.Length == 0 ? null : clean;
    }
}

public sealed class LegacySoftDuplicateDetector(ReserveForceDbContext dbContext)
{
    public async Task<int> DetectAsync(string importBatchId, CancellationToken cancellationToken = default)
    {
        var oldConflicts = dbContext.ImportConflicts
            .Where(conflict => conflict.ImportBatchId == importBatchId && conflict.ConflictType == "SOFT_DUPLICATE");
        dbContext.ImportConflicts.RemoveRange(oldConflicts);

        var rows = await dbContext.ImportRows
            .Where(row => row.ImportBatchId == importBatchId && row.CitizenIdNormalized == null)
            .ToListAsync(cancellationToken);
        var people = await dbContext.QuanNhan
            .Where(person => person.DeletedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var row in rows)
        {
            var rowKey = SoftDuplicateKey.FromRow(row);
            if (rowKey is null)
            {
                continue;
            }

            var match = people.FirstOrDefault(person => SoftDuplicateKey.FromPerson(person)?.Equals(rowKey) == true);
            if (match is null)
            {
                continue;
            }

            dbContext.ImportConflicts.Add(new ImportConflict
            {
                ImportBatchId = row.ImportBatchId,
                ImportRowId = row.Id,
                ExistingQuanNhanId = match.Id,
                ConflictType = "SOFT_DUPLICATE",
                Status = "PENDING"
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await dbContext.ImportConflicts
            .CountAsync(conflict => conflict.ImportBatchId == importBatchId && conflict.ConflictType == "SOFT_DUPLICATE", cancellationToken);
    }
}

internal sealed record SoftDuplicateKey(string Name, string Birth, string Address)
{
    public static SoftDuplicateKey? FromRow(ImportRow row)
    {
        using var document = JsonDocument.Parse(row.RawJson);
        var root = document.RootElement;
        return Build(
            Read(root, "full_name_raw"),
            Read(root, "legacy_birth_raw"),
            Read(root, "legacy_current_address_raw"));
    }

    public static SoftDuplicateKey? FromPerson(QuanNhan person)
    {
        if (string.IsNullOrWhiteSpace(person.SourceRawJson))
        {
            return null;
        }

        using var document = JsonDocument.Parse(person.SourceRawJson);
        var root = document.RootElement;
        return Build(
            person.FullName,
            Read(root, "legacy_birth_raw") ?? FindCell(root, "nam sinh", "ngay sinh"),
            Read(root, "legacy_current_address_raw") ?? FindCell(root, "dia chi sau", "dia chi hien", "noi o", "cu tru"));
    }

    private static SoftDuplicateKey? Build(string? name, string? birth, string? address)
    {
        var normalizedName = LegacyExcelIntakeService.NormalizeForMatch(name);
        var normalizedBirth = LegacyExcelIntakeService.NormalizeForMatch(birth);
        var normalizedAddress = LegacyExcelIntakeService.NormalizeForMatch(address);
        return normalizedName.Length == 0 || normalizedBirth.Length == 0 || normalizedAddress.Length == 0
            ? null
            : new SoftDuplicateKey(normalizedName, normalizedBirth, normalizedAddress);
    }

    private static string? FindCell(JsonElement root, params string[] labels)
    {
        if (!root.TryGetProperty("legacy_cells", out var cells) && !root.TryGetProperty("sheet1_cells", out cells))
        {
            return null;
        }

        foreach (var cell in cells.EnumerateArray())
        {
            var header = LegacyExcelIntakeService.NormalizeForMatch(Read(cell, "header"));
            if (labels.Any(label => header.Contains(LegacyExcelIntakeService.NormalizeForMatch(label), StringComparison.Ordinal)))
            {
                return Read(cell, "value");
            }
        }

        return null;
    }

    private static string? Read(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var property) && property.ValueKind != JsonValueKind.Null
            ? property.GetString()
            : null;
    }
}

public sealed record LegacyExcelColumn(int ColumnNumber, string ColumnLetter, string Header);

public sealed record LegacyExcelMappingSuggestion(
    int? SttColumn,
    int? FullNameColumn,
    int? CitizenIdColumn,
    int? BirthColumn,
    int? CurrentAddressColumn,
    int? PhoneColumn,
    int? RankColumn,
    int? TitleColumn,
    int? FormerUnitColumn);

public sealed record LegacyExcelAnalysis(
    IReadOnlyList<string> Sheets,
    string SelectedSheet,
    int HeaderRow,
    IReadOnlyList<LegacyExcelColumn> Headers,
    LegacyExcelMappingSuggestion Suggestions);

public sealed record LegacyExcelMapping(
    string SheetName,
    int HeaderRow,
    int? SttColumn,
    int? FullNameColumn,
    int? CitizenIdColumn,
    int? BirthColumn,
    int? CurrentAddressColumn,
    int? PhoneColumn,
    int? RankColumn,
    int? TitleColumn,
    int? FormerUnitColumn);

public sealed record LegacyExcelCell(
    int ColumnNumber,
    string ColumnLetter,
    string Header,
    string? MappedField,
    string? Value);

public sealed record LegacyExcelDraftRow(
    int RowNumber,
    string? Stt,
    string FullName,
    string? CitizenId,
    string? Birth,
    string? CurrentAddress,
    string? Phone,
    string? Rank,
    string? Title,
    string? FormerUnit,
    IReadOnlyList<LegacyExcelCell> Cells);
