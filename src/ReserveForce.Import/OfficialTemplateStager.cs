using System.Text.Json;
using ClosedXML.Excel;
using ReserveForce.Data;
using ReserveForce.Template;

namespace ReserveForce.Import;

public sealed class OfficialTemplateStager(ReserveForceDbContext dbContext)
{
    private static readonly string[] StagedSheets =
    [
        "1.Thông tin chung",
        "4.Thông tin đăng ký ngạch dự bị",
        "5.Thông tin sắp xếp đơn vị DBĐV"
    ];

    public async Task<ImportBatch> StageAsync(string workbookPath, CancellationToken cancellationToken = default)
    {
        if (!OfficialTemplateDetector.IsOfficialTemplate(workbookPath))
        {
            throw new InvalidDataException("Workbook is not the official QNDB template.");
        }

        var batch = new ImportBatch
        {
            SourceType = "OFFICIAL_TEMPLATE",
            Status = "PENDING"
        };
        dbContext.ImportBatches.Add(batch);

        var inspection = OfficialTemplateDetector.Inspect(workbookPath);
        using var workbook = new XLWorkbook(workbookPath);
        foreach (var sheetName in StagedSheets)
        {
            StageSheet(
                workbook.Worksheet(sheetName),
                inspection.Sheet(sheetName),
                inspection.ValidationLookups,
                batch);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return batch;
    }

    private static void StageSheet(
        IXLWorksheet sheet,
        SheetInspection sheetInspection,
        IReadOnlyDictionary<string, ValidationLookup> validationLookups,
        ImportBatch batch)
    {
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow < 8)
        {
            return;
        }

        for (var rowNumber = 8; rowNumber <= lastRow; rowNumber++)
        {
            var stt = Clean(sheet.Cell(rowNumber, 1).GetString());
            if (stt is null)
            {
                continue;
            }

            var citizenIdRaw = Clean(sheet.Cell(rowNumber, 2).GetString());
            var fullNameRaw = sheet.Name == "1.Thông tin chung"
                ? Clean(sheet.Cell(rowNumber, 6).GetString())
                : null;
            batch.Rows.Add(new ImportRow
            {
                ImportBatchId = batch.Id,
                SheetName = sheet.Name,
                RowNumber = rowNumber,
                Stt = stt,
                CitizenIdNormalized = QuanNhan.NormalizeCitizenId(citizenIdRaw),
                RawJson = BuildRawJson(sheet, sheetInspection, validationLookups, rowNumber, stt, citizenIdRaw, fullNameRaw)
            });
        }
    }

    private static string BuildRawJson(
        IXLWorksheet sheet,
        SheetInspection sheetInspection,
        IReadOnlyDictionary<string, ValidationLookup> validationLookups,
        int rowNumber,
        string stt,
        string? citizenIdRaw,
        string? fullNameRaw)
    {
        var payload = new Dictionary<string, object?>
        {
            ["row_number"] = rowNumber,
            ["stt"] = stt,
            ["citizen_id_raw"] = citizenIdRaw,
            ["full_name_raw"] = fullNameRaw
        };

        if (sheet.Name == "1.Thông tin chung")
        {
            payload["sheet1_cells"] = sheetInspection.Headers
                .Select(header =>
                {
                    var value = Clean(sheet.Cell(rowNumber, header.ColumnNumber).GetString());
                    return new
                    {
                        column_number = header.ColumnNumber,
                        column_letter = header.ColumnLetter,
                        header = header.DisplayName,
                        row6 = header.Row6,
                        row7 = header.Row7,
                        is_required = header.IsRequired,
                        is_hidden = header.IsHidden,
                        validation_formula = header.ValidationFormula,
                        validation_values = header.ValidationFormula is not null &&
                                            validationLookups.TryGetValue(header.ValidationFormula, out var lookup)
                            ? lookup.Values
                            : Array.Empty<string>(),
                        value
                    };
                })
                .ToArray();
        }

        return JsonSerializer.Serialize(payload);
    }

    private static string? Clean(string value)
    {
        var clean = value.Trim();
        return clean.Length == 0 ? null : clean;
    }
}
