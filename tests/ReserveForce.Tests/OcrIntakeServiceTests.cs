using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class OcrIntakeServiceTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();

    [Fact]
    public async Task StagesSidecarRowsForReviewWithOcrMetadata()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        await File.WriteAllTextAsync(sourcePath, "fake image placeholder");
        var response = OcrSidecarResponse.Parse("""
                                                {
                                                  "request_id": "r1",
                                                  "status": "ok",
                                                  "source_kind": "image",
                                                  "engine": {
                                                    "sidecar_version": "0.1",
                                                    "ocr_recognizer": "vietocr-seq2seq",
                                                    "layout_engine": "deepdoc-dla",
                                                    "table_engine": "deepdoc-tsr"
                                                  },
                                                  "pages": [
                                                    {"page_number": 1, "parse_mode": "ocr", "plain_text": "page text", "warnings": []}
                                                  ],
                                                  "draft_rows": [
                                                    {
                                                      "row_number_hint": 1,
                                                      "full_name_raw": "Nguyen Van A",
                                                      "citizen_id_raw": "",
                                                      "legacy_birth_raw": "1950",
                                                      "legacy_current_address_raw": "1 Test",
                                                      "legacy_phone_raw": "0900000000",
                                                      "legacy_rank_raw": "Đại tá",
                                                      "legacy_title_raw": "Trưởng phòng",
                                                      "legacy_former_unit_raw": "Đơn vị cũ",
                                                      "source_text": "row text",
                                                      "warnings": ["low_confidence_title"],
                                                      "ocr_meta": {"page_number": 1, "confidence": 0.88, "candidates": {"title": ["Trưởng phòng"]}}
                                                    }
                                                  ],
                                                  "warnings": [],
                                                  "errors": []
                                                }
                                                """);

        try
        {
            var service = new OcrIntakeService(database.Context, new StaticOcrAnalyzer(response));
            var draftRows = OcrIntakeService.ToDraftRows(response);
            var edited = draftRows
                .Select(row => row with { Title = "Chỉ huy trưởng" })
                .ToArray();

            var batch = await service.StageAsync(sourcePath, response, edited);

            Assert.Equal("OCR", batch.SourceType);
            Assert.Equal("PENDING", batch.Status);
            Assert.Equal(0, await database.Context.QuanNhan.CountAsync());
            var importRow = await database.Context.ImportRows.SingleAsync();
            Assert.Equal("1.Thông tin chung", importRow.SheetName);
            Assert.Null(importRow.CitizenIdNormalized);
            using var document = JsonDocument.Parse(importRow.RawJson);
            var root = document.RootElement;
            Assert.Equal("OCR", root.GetProperty("source_type").GetString());
            Assert.Equal(Path.GetFileName(sourcePath), root.GetProperty("source_file").GetString());
            Assert.Equal("row text", root.GetProperty("source_text").GetString());
            Assert.Equal("Chỉ huy trưởng", root.GetProperty("legacy_title_raw").GetString());
            Assert.Equal("Chỉ huy trưởng", root.GetProperty("sheet1_cells")[5].GetProperty("value").GetString());
            Assert.Equal(0.88, root.GetProperty("ocr_meta").GetProperty("confidence").GetDouble());
            Assert.Contains(await database.Context.DataQualityIssues.ToListAsync(),
                issue => issue.IssueCode == "MISSING_CCCD");
            Assert.Contains(await database.Context.DataQualityIssues.ToListAsync(),
                issue => issue.IssueCode == "OCR_WARNING" && issue.Message == "low_confidence_title");
        }
        finally
        {
            File.Delete(sourcePath);
        }
    }

    [OfficialWorkbookFact]
    public async Task CommittedOcrRowsExportToOfficialTemplate()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        await File.WriteAllTextAsync(sourcePath, "fake image placeholder");
        var response = OcrSidecarResponse.Parse("""
                                                {
                                                  "request_id": "r1",
                                                  "status": "ok",
                                                  "source_kind": "image",
                                                  "engine": {"sidecar_version": "0.1"},
                                                  "pages": [{"page_number": 1, "parse_mode": "ocr", "plain_text": "page text", "warnings": []}],
                                                  "draft_rows": [
                                                    {
                                                      "row_number_hint": 1,
                                                      "full_name_raw": "Tran Thi B",
                                                      "citizen_id_raw": "079123456789",
                                                      "legacy_birth_raw": "1967",
                                                      "legacy_current_address_raw": "Phuong Ben Nghe",
                                                      "legacy_phone_raw": "0911111111",
                                                      "legacy_rank_raw": "Thượng tá",
                                                      "legacy_title_raw": "Phó trưởng phòng",
                                                      "legacy_former_unit_raw": "Đơn vị Y",
                                                      "source_text": "row text",
                                                      "warnings": [],
                                                      "ocr_meta": {"page_number": 1, "confidence": 0.95}
                                                    }
                                                  ],
                                                  "warnings": [],
                                                  "errors": []
                                                }
                                                """);

        try
        {
            var service = new OcrIntakeService(database.Context, new StaticOcrAnalyzer(response));
            var batch = await service.StageAsync(sourcePath, response, OcrIntakeService.ToDraftRows(response));
            await new OfficialTemplateImportPipeline(database.Context).CommitReviewedAsync(batch.Id);
            await new OfficialTemplateExporter(database.Context).ExportAsync(WorkbookPath, outputPath, overwrite: true);

            using var workbook = new XLWorkbook(outputPath);
            var sheet = workbook.Worksheet("1.Thông tin chung");
            Assert.Equal("079123456789", sheet.Cell(8, 2).GetString());
            Assert.Equal("1967", sheet.Cell(8, 5).GetString());
            Assert.Equal("Tran Thi B", sheet.Cell(8, 6).GetString());
            Assert.Equal("Phuong Ben Nghe", sheet.Cell(8, 32).GetString());
            Assert.Equal("Thượng tá", sheet.Cell(8, 45).GetString());
            Assert.Equal("Phó trưởng phòng", sheet.Cell(8, 47).GetString());
            Assert.Equal("Đơn vị Y", sheet.Cell(8, 49).GetString());
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    private sealed class StaticOcrAnalyzer(OcrSidecarResponse response) : IOcrDocumentAnalyzer
    {
        public Task<OcrSidecarResponse> AnalyzeAsync(OcrSidecarRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(response);
        }
    }
}
