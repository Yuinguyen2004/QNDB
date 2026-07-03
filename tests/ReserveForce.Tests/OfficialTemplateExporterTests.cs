using System.Security.Cryptography;
using ClosedXML.Excel;
using ReserveForce.Data;
using ReserveForce.Import;
using ReserveForce.Template;

namespace ReserveForce.Tests;

public sealed class OfficialTemplateExporterTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();

    [OfficialWorkbookFact]
    public async Task ExportsImportedPeopleIntoOfficialTemplateCopy()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            CitizenIdNormalized = "012345678901",
            FullName = "TEST PERSON",
            FullNameNormalized = "TEST PERSON"
        });
        await database.Context.SaveChangesAsync();

        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        var sourceHash = Sha256(WorkbookPath);

        try
        {
            var exported = await new OfficialTemplateExporter(database.Context)
                .ExportAsync(WorkbookPath, outputPath);

            Assert.Equal(1, exported);
            Assert.True(OfficialTemplateDetector.IsOfficialTemplate(outputPath));
            Assert.Equal(sourceHash, Sha256(WorkbookPath));

            using var workbook = new XLWorkbook(outputPath);
            var sheet = workbook.Worksheet("1.Thông tin chung");
            Assert.Equal("1", sheet.Cell(8, 1).GetString());
            Assert.Equal("012345678901", sheet.Cell(8, 2).GetString());
            Assert.Equal("TEST PERSON", sheet.Cell(8, 6).GetString());
            Assert.True(workbook.Worksheets.Contains("DuLieuThamChieu"));
            Assert.Equal(XLWorksheetVisibility.Hidden, workbook.Worksheet("DuLieuThamChieu").Visibility);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [OfficialWorkbookFact]
    public async Task SkipsSoftDeletedPeople()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            CitizenIdNormalized = "012345678901",
            FullName = "ACTIVE PERSON",
            FullNameNormalized = "ACTIVE PERSON"
        });
        database.Context.QuanNhan.Add(new QuanNhan
        {
            CitizenIdNormalized = "012345678902",
            FullName = "DELETED PERSON",
            FullNameNormalized = "DELETED PERSON",
            DeletedAt = DateTimeOffset.UtcNow
        });
        await database.Context.SaveChangesAsync();

        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");

        try
        {
            var exported = await new OfficialTemplateExporter(database.Context)
                .ExportAsync(WorkbookPath, outputPath);

            Assert.Equal(1, exported);
            using var workbook = new XLWorkbook(outputPath);
            var sheet = workbook.Worksheet("1.Thông tin chung");
            Assert.Equal("ACTIVE PERSON", sheet.Cell(8, 6).GetString());
            Assert.DoesNotContain("DELETED PERSON", sheet.CellsUsed().Select(cell => cell.GetString()));
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [OfficialWorkbookFact]
    public async Task ExportsStoredSheetOneTemplateFields()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            CitizenIdNormalized = "012345678901",
            FullName = "TEST PERSON",
            FullNameNormalized = "TEST PERSON",
            SourceRawJson = """
                            {
                                "sheet1_cells": [
                                    {"column_number": 3, "value": "Hạng một"},
                                    {"column_number": 5, "value": "01/02/1990"},
                                    {"column_number": 7, "value": "Nam"},
                                    {"column_number": 18, "value": "Hà Nội"}
                                ]
                            }
                            """
        });
        await database.Context.SaveChangesAsync();

        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");

        try
        {
            await new OfficialTemplateExporter(database.Context).ExportAsync(WorkbookPath, outputPath);

            using var workbook = new XLWorkbook(outputPath);
            var sheet = workbook.Worksheet("1.Thông tin chung");
            Assert.Equal("Hạng một", sheet.Cell(8, 3).GetString());
            Assert.Equal("01/02/1990", sheet.Cell(8, 5).GetString());
            Assert.Equal("Nam", sheet.Cell(8, 7).GetString());
            Assert.Equal("Hà Nội", sheet.Cell(8, 18).GetString());
            Assert.Equal("012345678901", sheet.Cell(8, 2).GetString());
            Assert.Equal("TEST PERSON", sheet.Cell(8, 6).GetString());
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [OfficialWorkbookFact]
    public async Task ExportsLegacySourceFieldsIntoOfficialTemplateColumns()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "LEGACY PERSON",
            FullNameNormalized = "LEGACY PERSON",
            SourceRawJson = """
                            {
                                "source_type": "LEGACY_EXCEL",
                                "full_name_raw": "LEGACY PERSON",
                                "legacy_birth_raw": "1950",
                                "legacy_current_address_raw": "1 Test, phường Nhiêu Lộc",
                                "legacy_phone_raw": "0900000000",
                                "legacy_rank_raw": "Đại tá",
                                "legacy_title_raw": "Trưởng phòng",
                                "legacy_former_unit_raw": "Đơn vị cũ"
                            }
                            """
        });
        await database.Context.SaveChangesAsync();

        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");

        try
        {
            await new OfficialTemplateExporter(database.Context).ExportAsync(WorkbookPath, outputPath);

            using var workbook = new XLWorkbook(outputPath);
            var sheet = workbook.Worksheet("1.Thông tin chung");
            Assert.Equal("1950", sheet.Cell(8, 5).GetString());
            Assert.Equal("LEGACY PERSON", sheet.Cell(8, 6).GetString());
            Assert.Equal("1 Test, phường Nhiêu Lộc", sheet.Cell(8, 32).GetString());
            Assert.Equal("Đại tá", sheet.Cell(8, 45).GetString());
            Assert.Equal("Trưởng phòng", sheet.Cell(8, 47).GetString());
            Assert.Equal("Đơn vị cũ", sheet.Cell(8, 49).GetString());
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [OfficialWorkbookFact]
    public async Task LegacyFallbackDoesNotOverrideSheetOneCells()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "LEGACY PERSON",
            FullNameNormalized = "LEGACY PERSON",
            SourceRawJson = """
                            {
                                "legacy_rank_raw": "Đại tá cũ",
                                "sheet1_cells": [
                                    {"column_number": 45, "value": "Thượng tá mới"}
                                ]
                            }
                            """
        });
        await database.Context.SaveChangesAsync();

        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");

        try
        {
            await new OfficialTemplateExporter(database.Context).ExportAsync(WorkbookPath, outputPath);

            using var workbook = new XLWorkbook(outputPath);
            Assert.Equal("Thượng tá mới", workbook.Worksheet("1.Thông tin chung").Cell(8, 45).GetString());
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
