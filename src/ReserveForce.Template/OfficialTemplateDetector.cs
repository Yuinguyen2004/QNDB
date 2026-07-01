using ClosedXML.Excel;

namespace ReserveForce.Template;

public sealed record SheetInspection(
    string Name,
    XLWorksheetVisibility Visibility,
    int LastRow,
    int LastColumn,
    IReadOnlyList<ColumnHeader> Headers,
    int DataRowsWithStt,
    int DataRowsWithCitizenId,
    IReadOnlyList<string> HiddenColumns,
    int MergedRangeCount,
    int DataValidationCount);

public sealed record ColumnHeader(
    int ColumnNumber,
    string ColumnLetter,
    string Row6,
    string Row7,
    bool IsRequired,
    bool IsHidden,
    string? ValidationFormula)
{
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Row7) ? Row6 : $"{Row6} / {Row7}";
}

public sealed record LookupItem(string Name, string? Code);

public sealed record ValidationLookup(
    string Formula,
    IReadOnlyList<LookupItem> Items)
{
    public IReadOnlyList<string> Values =>
        Items.Select(item => item.Name).ToArray();
}

public sealed record TemplateInspection(
    IReadOnlyList<string> SheetNames,
    IReadOnlyList<SheetInspection> Sheets,
    IReadOnlyDictionary<string, ValidationLookup> ValidationLookups)
{
    public SheetInspection Sheet(string name) =>
        Sheets.Single(sheet => sheet.Name == name);
}

public static class OfficialTemplateDetector
{
    public static readonly string[] ExpectedSheetNames =
    [
        "1.Thông tin chung",
        "2.Thông tin thân nhân",
        "3.Quá trình cấp thẻ định danh",
        "4.Thông tin đăng ký ngạch dự bị",
        "5.Thông tin sắp xếp đơn vị DBĐV",
        "6.Thông tin tăng giảm",
        "7.Thông tin đăng ký vắng mặt",
        "8.Thông tin đăng ký di chuyển",
        "9.Quá trình huấn luyện ngạch DB",
        "DuLieuThamChieu",
        "DataSelect"
    ];

    public static TemplateInspection Inspect(string path)
    {
        using var workbook = new XLWorkbook(path);
        var sheets = workbook.Worksheets
            .Select(InspectSheet)
            .ToArray();

        return new TemplateInspection(
            sheets.Select(sheet => sheet.Name).ToArray(),
            sheets,
            ReadValidationLookups(workbook, sheets));
    }

    public static bool IsOfficialTemplate(string path)
    {
        var inspection = Inspect(path);

        return inspection.SheetNames.SequenceEqual(ExpectedSheetNames)
            && inspection.Sheet("DuLieuThamChieu").Visibility == XLWorksheetVisibility.Hidden
            && inspection.Sheet("DataSelect").Visibility == XLWorksheetVisibility.Hidden
            && HasMergedHeaders(inspection.Sheet("1.Thông tin chung"));
    }

    public static bool HasAlignedSttRows(TemplateInspection inspection)
    {
        var expected = inspection.Sheet("1.Thông tin chung").DataRowsWithStt;

        return expected > 0
            && inspection.Sheet("4.Thông tin đăng ký ngạch dự bị").DataRowsWithStt == expected
            && inspection.Sheet("5.Thông tin sắp xếp đơn vị DBĐV").DataRowsWithStt == expected;
    }

    private static SheetInspection InspectSheet(IXLWorksheet sheet)
    {
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
        var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;

        var hiddenColumns = Enumerable.Range(1, lastColumn)
            .Where(column => sheet.Column(column).IsHidden)
            .Select(column => sheet.Column(column).ColumnLetter())
            .ToArray();

        return new SheetInspection(
            sheet.Name,
            sheet.Visibility,
            lastRow,
            lastColumn,
            ReadHeaders(sheet, lastColumn),
            CountNonEmptyRows(sheet, 1, lastRow),
            CountNonEmptyRows(sheet, 2, lastRow),
            hiddenColumns,
            sheet.MergedRanges.Count,
            sheet.DataValidations.Count());
    }

    private static bool HasMergedHeaders(SheetInspection sheet) =>
        sheet.MergedRangeCount > 0 && sheet.LastRow >= 8;

    private static int CountNonEmptyRows(IXLWorksheet sheet, int column, int lastRow) =>
        lastRow < 8
            ? 0
            : Enumerable.Range(8, lastRow - 7)
                .Count(row => !string.IsNullOrWhiteSpace(sheet.Cell(row, column).GetString()));

    private static ColumnHeader[] ReadHeaders(IXLWorksheet sheet, int lastColumn) =>
        Enumerable.Range(1, lastColumn)
            .Select(column =>
            {
                var row6 = NormalizeHeader(sheet.Cell(6, column).GetString());
                var row7 = NormalizeHeader(sheet.Cell(7, column).GetString());

                return new ColumnHeader(
                    column,
                    sheet.Column(column).ColumnLetter(),
                    row6,
                    row7,
                    row6.Contains('*') || row7.Contains('*'),
                    sheet.Column(column).IsHidden,
                    ReadListValidationFormula(sheet, column));
            })
            .ToArray();

    private static string NormalizeHeader(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string? ReadListValidationFormula(IXLWorksheet sheet, int column)
    {
        var cell = sheet.Cell(8, column);
        var validation = sheet.DataValidations.GetAllInRange(cell.AsRange().RangeAddress)
            .FirstOrDefault(candidate => candidate.AllowedValues == XLAllowedValues.List);

        return validation?.Value;
    }

    private static Dictionary<string, ValidationLookup> ReadValidationLookups(
        XLWorkbook workbook,
        IEnumerable<SheetInspection> sheets)
    {
        return sheets
            .SelectMany(sheet => sheet.Headers)
            .Select(header => header.ValidationFormula)
            .Where(formula => !string.IsNullOrWhiteSpace(formula))
            .Distinct(StringComparer.Ordinal)
            .Select(formula => ReadValidationLookup(workbook, formula!))
            .Where(lookup => lookup is not null)
            .ToDictionary(lookup => lookup!.Formula, lookup => lookup!, StringComparer.Ordinal);
    }

    private static ValidationLookup? ReadValidationLookup(XLWorkbook workbook, string formula)
    {
        var separator = formula.IndexOf('!');
        if (separator <= 0 || separator == formula.Length - 1)
        {
            return null;
        }

        var sheetName = formula[..separator].Trim('\'');
        var rangeAddress = formula[(separator + 1)..];
        if (!workbook.TryGetWorksheet(sheetName, out var sheet))
        {
            return null;
        }

        var range = sheet.Range(rangeAddress);
        var nameColumn = range.FirstCell().Address.ColumnNumber;
        var codeColumn = nameColumn + 1;

        var items = range.Rows()
            .Select(row =>
            {
                var name = NormalizeHeader(row.Cell(1).GetString());
                var code = NormalizeHeader(sheet.Cell(row.FirstCell().Address.RowNumber, codeColumn).GetString());

                return new LookupItem(name, code.Length == 0 ? null : code);
            })
            .Where(item => item.Name.Length > 0)
            .ToArray();

        return new ValidationLookup(formula, items);
    }
}
