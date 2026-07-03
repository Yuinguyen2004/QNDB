using ClosedXML.Excel;
using ReserveForce.Template;

namespace ReserveForce.Import;

public sealed class FakePilotWorkbookGenerator
{
    private static readonly string[] BusinessSheets =
    [
        "1.Thông tin chung",
        "2.Thông tin thân nhân",
        "3.Quá trình cấp thẻ định danh",
        "4.Thông tin đăng ký ngạch dự bị",
        "5.Thông tin sắp xếp đơn vị DBĐV",
        "6.Thông tin tăng giảm",
        "7.Thông tin đăng ký vắng mặt",
        "8.Thông tin đăng ký di chuyển",
        "9.Quá trình huấn luyện ngạch DB"
    ];

    private static readonly FakePilotRow[] Rows =
    [
        new("1", "900000000001", "FAKE PILOT VALID", "Khong co trong danh muc"),
        new("2", null, "FAKE PILOT MISSING CCCD", "Nam"),
        new("3", "123", "FAKE PILOT INVALID CCCD", "Nam"),
        new("4", "900000000004", "FAKE PILOT DUPLICATE A", "Nam"),
        new("5", "900000000004", "FAKE PILOT DUPLICATE B", "Nam"),
        new("6", "900000000005", "FAKE PILOT UPDATE CANDIDATE", "Nam"),
        new("7", "900000000006", null, "Nam")
    ];

    public IReadOnlyList<FakePilotRow> FakeRows => Rows;

    public void Generate(string templatePath, string outputPath)
    {
        if (File.Exists(outputPath))
        {
            throw new IOException("Output workbook already exists.");
        }

        OfficialTemplateWorkbook.CopyTemplate(templatePath, outputPath);
        using var workbook = new XLWorkbook(outputPath);
        foreach (var sheetName in BusinessSheets)
        {
            ClearBusinessRows(workbook.Worksheet(sheetName));
        }

        FillSheetOne(workbook.Worksheet("1.Thông tin chung"));
        FillAlignedSheet(workbook.Worksheet("4.Thông tin đăng ký ngạch dự bị"));
        FillAlignedSheet(workbook.Worksheet("5.Thông tin sắp xếp đơn vị DBĐV"));
        workbook.Save();
    }

    private static void ClearBusinessRows(IXLWorksheet sheet)
    {
        var lastRow = Math.Max(sheet.LastRowUsed()?.RowNumber() ?? 8, 8);
        var lastColumn = Math.Max(sheet.LastColumnUsed()?.ColumnNumber() ?? 1, 1);
        sheet.Range(8, 1, lastRow, lastColumn).Clear(XLClearOptions.Contents);
    }

    private static void FillSheetOne(IXLWorksheet sheet)
    {
        for (var index = 0; index < Rows.Length; index++)
        {
            var row = 8 + index;
            var fake = Rows[index];
            sheet.Cell(row, 1).Value = fake.Stt;
            sheet.Cell(row, 2).Value = fake.CitizenId;
            sheet.Cell(row, 3).Value = "Hạng 1";
            sheet.Cell(row, 5).Value = "01/01/1990";
            sheet.Cell(row, 6).Value = fake.FullName;
            sheet.Cell(row, 7).Value = fake.Gender;
        }
    }

    private static void FillAlignedSheet(IXLWorksheet sheet)
    {
        for (var index = 0; index < Rows.Length; index++)
        {
            var row = 8 + index;
            var fake = Rows[index];
            sheet.Cell(row, 1).Value = fake.Stt;
            sheet.Cell(row, 2).Value = fake.CitizenId;
        }
    }
}

public sealed record FakePilotRow(string Stt, string? CitizenId, string? FullName, string Gender);
