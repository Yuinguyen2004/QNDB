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

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
