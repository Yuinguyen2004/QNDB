using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Template;

namespace ReserveForce.Import;

public sealed class OfficialTemplateExporter(ReserveForceDbContext dbContext)
{
    private const string GeneralSheetName = "1.Thông tin chung";

    public async Task<int> ExportAsync(
        string templatePath,
        string outputPath,
        bool overwrite = false,
        CancellationToken cancellationToken = default)
    {
        if (File.Exists(outputPath) && !overwrite)
        {
            throw new IOException("Output workbook already exists.");
        }

        var people = (await dbContext.QuanNhan
                .AsNoTracking()
                .Where(person => person.DeletedAt == null)
                .ToListAsync(cancellationToken))
            .OrderBy(person => person.FullNameNormalized)
            .ThenBy(person => person.Id)
            .ToList();
        var tempPath = Path.Combine(
            Path.GetDirectoryName(Path.GetFullPath(outputPath)) ?? Directory.GetCurrentDirectory(),
            $".{Path.GetFileNameWithoutExtension(outputPath)}-{Guid.NewGuid():N}.tmp.xlsx");

        try
        {
            OfficialTemplateWorkbook.CopyTemplate(templatePath, tempPath, overwrite: true);

            using (var workbook = new XLWorkbook(tempPath))
            {
                var sheet = workbook.Worksheet(GeneralSheetName);
                var lastRow = Math.Max(sheet.LastRowUsed()?.RowNumber() ?? 8, 8);
                sheet.Range(8, 1, lastRow, 94).Clear(XLClearOptions.Contents);

                for (var index = 0; index < people.Count; index++)
                {
                    var rowNumber = 8 + index;
                    var person = people[index];
                    WriteSourceCells(sheet, rowNumber, person.SourceRawJson);
                    sheet.Cell(rowNumber, 1).Value = index + 1;
                    sheet.Cell(rowNumber, 2).Value = person.CitizenIdNormalized;
                    sheet.Cell(rowNumber, 6).Value = person.FullName;
                }

                workbook.Save();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
            File.Move(tempPath, outputPath);
            return people.Count;
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static void WriteSourceCells(IXLWorksheet sheet, int rowNumber, string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return;
        }

        using var document = JsonDocument.Parse(rawJson);
        if (!document.RootElement.TryGetProperty("sheet1_cells", out var cells))
        {
            return;
        }

        foreach (var cell in cells.EnumerateArray())
        {
            if (!cell.TryGetProperty("column_number", out var columnNumber) ||
                !cell.TryGetProperty("value", out var value))
            {
                continue;
            }

            sheet.Cell(rowNumber, columnNumber.GetInt32()).Value = value.ValueKind == JsonValueKind.Null
                ? string.Empty
                : value.GetString();
        }
    }
}
