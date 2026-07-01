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

        using var workbook = new XLWorkbook(workbookPath);
        foreach (var sheetName in StagedSheets)
        {
            StageSheet(workbook.Worksheet(sheetName), batch);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return batch;
    }

    private static void StageSheet(IXLWorksheet sheet, ImportBatch batch)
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
                RawJson = JsonSerializer.Serialize(new
                {
                    row_number = rowNumber,
                    stt,
                    citizen_id_raw = citizenIdRaw,
                    full_name_raw = fullNameRaw
                })
            });
        }
    }

    private static string? Clean(string value)
    {
        var clean = value.Trim();
        return clean.Length == 0 ? null : clean;
    }
}
