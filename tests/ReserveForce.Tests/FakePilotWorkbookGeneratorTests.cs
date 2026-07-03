using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using ReserveForce.Data;
using ReserveForce.Import;
using ReserveForce.Template;

namespace ReserveForce.Tests;

public sealed class FakePilotWorkbookGeneratorTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();

    [OfficialWorkbookFact]
    public void GeneratesOfficialTemplateCopyWithoutChangingSource()
    {
        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        var beforeHash = Sha256(WorkbookPath);

        try
        {
            new FakePilotWorkbookGenerator().Generate(WorkbookPath, outputPath);

            Assert.Equal(beforeHash, Sha256(WorkbookPath));
            Assert.True(OfficialTemplateDetector.IsOfficialTemplate(outputPath));
            var inspection = OfficialTemplateDetector.Inspect(outputPath);
            Assert.Equal(7, inspection.Sheet("1.Thông tin chung").DataRowsWithStt);
            Assert.Equal(7, inspection.Sheet("4.Thông tin đăng ký ngạch dự bị").DataRowsWithStt);
            Assert.Equal(7, inspection.Sheet("5.Thông tin sắp xếp đơn vị DBĐV").DataRowsWithStt);

            using var workbook = new XLWorkbook(outputPath);
            var sheet = workbook.Worksheet("1.Thông tin chung");
            Assert.Equal("FAKE PILOT VALID", sheet.Cell(8, 6).GetString());
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [OfficialWorkbookFact]
    public async Task GeneratedWorkbookExercisesReviewIssuesAndConflict()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        database.Context.QuanNhan.Add(new QuanNhan
        {
            CitizenIdNormalized = "900000000005",
            FullName = "EXISTING FAKE PILOT",
            FullNameNormalized = "EXISTING FAKE PILOT"
        });
        await database.Context.SaveChangesAsync();

        try
        {
            new FakePilotWorkbookGenerator().Generate(WorkbookPath, outputPath);
            var batch = await new OfficialTemplateImportPipeline(database.Context).StageForReviewAsync(outputPath);

            var issueCodes = await database.Context.DataQualityIssues
                .Where(issue => issue.ImportBatchId == batch.Id)
                .Select(issue => issue.IssueCode)
                .Distinct()
                .ToListAsync();
            Assert.Contains("MISSING_CCCD", issueCodes);
            Assert.Contains("INVALID_CCCD", issueCodes);
            Assert.Contains("DUPLICATE_CCCD", issueCodes);
            Assert.Contains("MISSING_FULL_NAME", issueCodes);
            Assert.Contains("MISSING_REQUIRED_FIELD", issueCodes);
            Assert.Contains("INVALID_LOOKUP_VALUE", issueCodes);
            Assert.Equal(3, await database.Context.ImportConflicts.CountAsync(conflict => conflict.ImportBatchId == batch.Id));
            Assert.Equal(21, batch.TotalRows);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [OfficialWorkbookFact]
    public void RefusesToOverwriteOutputWorkbook()
    {
        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        File.WriteAllText(outputPath, "existing");

        try
        {
            Assert.Throws<IOException>(() => new FakePilotWorkbookGenerator().Generate(WorkbookPath, outputPath));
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
