using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class StagedCccdQualityScannerTests
{
    [Fact]
    public async Task CreatesWarningForMissingCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: null);

        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        var issue = await database.Context.DataQualityIssues.SingleAsync();
        Assert.Equal("WARNING", issue.Severity);
        Assert.Equal("MISSING_CCCD", issue.IssueCode);
    }

    [Fact]
    public async Task CreatesErrorForInvalidCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "123");

        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        var issue = await database.Context.DataQualityIssues.SingleAsync();
        Assert.Equal("ERROR", issue.Severity);
        Assert.Equal("INVALID_CCCD", issue.IssueCode);
    }

    [Fact]
    public async Task CreatesNoIssueForValidCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "079123456789");

        var count = await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        Assert.Equal(0, count);
        Assert.Equal(0, await database.Context.DataQualityIssues.CountAsync());
    }

    [Fact]
    public async Task ClearsExistingBatchIssuesBeforeRescan()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: null);
        var scanner = new StagedCccdQualityScanner(database.Context);

        await scanner.ScanAsync(batch.Id);
        await scanner.ScanAsync(batch.Id);

        Assert.Equal(1, await database.Context.DataQualityIssues.CountAsync());
    }

    [Fact]
    public async Task CreatesErrorsForDuplicateCitizenIdInSheetOne()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "079123456789");
        batch.Rows.Add(NewRow(batch.Id, "1.Thông tin chung", rowNumber: 9, stt: "2", citizenIdNormalized: "079123456789"));
        await database.Context.SaveChangesAsync();

        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        var issues = await database.Context.DataQualityIssues
            .OrderBy(issue => issue.ImportRowId)
            .ToListAsync();
        Assert.Equal(2, issues.Count);
        Assert.All(issues, issue =>
        {
            Assert.Equal("ERROR", issue.Severity);
            Assert.Equal("DUPLICATE_CCCD", issue.IssueCode);
        });
    }

    [Fact]
    public async Task AllowsSameCitizenIdAcrossDifferentSheets()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "079123456789");
        batch.Rows.Add(NewRow(batch.Id, "4.Thông tin đăng ký ngạch dự bị", rowNumber: 8, stt: "1", citizenIdNormalized: "079123456789"));
        await database.Context.SaveChangesAsync();

        var count = await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        Assert.Equal(0, count);
    }

    [Fact]
    public async Task DuplicateCitizenIdRowsAreSkippedByCommit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "079123456789");
        batch.Rows.Single().RawJson = """{"full_name_raw":"DUPLICATE ONE"}""";
        batch.Rows.Add(NewRow(batch.Id, "1.Thông tin chung", rowNumber: 9, stt: "2", citizenIdNormalized: "079123456789"));
        batch.Rows.Add(NewRow(batch.Id, "1.Thông tin chung", rowNumber: 10, stt: "3", citizenIdNormalized: "012345678901"));
        await database.Context.SaveChangesAsync();

        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);
        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        var person = await database.Context.QuanNhan.SingleAsync();
        Assert.Equal("012345678901", person.CitizenIdNormalized);
        Assert.Equal(2, await database.Context.ImportRows.CountAsync(row => row.CommitOutcome == "SKIPPED_ERROR"));
        Assert.Equal(1, await database.Context.ImportRows.CountAsync(row => row.CommitOutcome == "CREATED"));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"full_name_raw":"   "}""")]
    public async Task CreatesErrorForMissingFullName(string rawJson)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "079123456789");
        batch.Rows.Single().RawJson = rawJson;
        await database.Context.SaveChangesAsync();

        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        var issue = await database.Context.DataQualityIssues.SingleAsync();
        Assert.Equal("ERROR", issue.Severity);
        Assert.Equal("MISSING_FULL_NAME", issue.IssueCode);
    }

    [Fact]
    public async Task RequiredSheetOneCellCreatesTemplateError()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "079123456789");
        batch.Rows.Single().RawJson = """
                                      {
                                        "full_name_raw": "TEST PERSON",
                                        "sheet1_cells": [
                                          {
                                            "column_letter": "F",
                                            "header": "Họ và tên*",
                                            "is_required": true,
                                            "value": null
                                          }
                                        ]
                                      }
                                      """;
        await database.Context.SaveChangesAsync();

        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        var issue = await database.Context.DataQualityIssues.SingleAsync(issue =>
            issue.IssueCode == "MISSING_REQUIRED_FIELD");
        Assert.Equal("WARNING", issue.Severity);
        Assert.Equal("Họ và tên*", issue.FieldName);
    }

    [Fact]
    public async Task InvalidSheetOneLookupCreatesTemplateError()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "079123456789");
        batch.Rows.Single().RawJson = """
                                      {
                                        "full_name_raw": "TEST PERSON",
                                        "sheet1_cells": [
                                          {
                                            "column_letter": "G",
                                            "header": "Giới tính",
                                            "is_required": false,
                                            "validation_values": ["Nam", "Nữ"],
                                            "value": "Khác"
                                          }
                                        ]
                                      }
                                      """;
        await database.Context.SaveChangesAsync();

        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        var issue = await database.Context.DataQualityIssues.SingleAsync(issue =>
            issue.IssueCode == "INVALID_LOOKUP_VALUE");
        Assert.Equal("WARNING", issue.Severity);
        Assert.Equal("Giới tính", issue.FieldName);
    }

    [Fact]
    public async Task MissingFullNameRowsAreSkippedByCommit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context, citizenIdNormalized: "079123456789");
        batch.Rows.Single().RawJson = "{}";
        batch.Rows.Add(NewRow(batch.Id, "1.Thông tin chung", rowNumber: 9, stt: "2", citizenIdNormalized: "012345678901"));
        await database.Context.SaveChangesAsync();

        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);
        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        var person = await database.Context.QuanNhan.SingleAsync();
        Assert.Equal("012345678901", person.CitizenIdNormalized);
        Assert.Equal(1, await database.Context.ImportRows.CountAsync(row => row.CommitOutcome == "SKIPPED_ERROR"));
        Assert.Equal(1, await database.Context.ImportRows.CountAsync(row => row.CommitOutcome == "CREATED"));
    }

    private static async Task<ImportBatch> SeedBatchAsync(
        ReserveForceDbContext dbContext,
        string? citizenIdNormalized)
    {
        var batch = new ImportBatch
        {
            SourceType = "OFFICIAL_TEMPLATE",
            Status = "PENDING"
        };
        batch.Rows.Add(new ImportRow
        {
            ImportBatchId = batch.Id,
            SheetName = "1.Thông tin chung",
            RowNumber = 8,
            Stt = "1",
            CitizenIdNormalized = citizenIdNormalized,
            RawJson = """{"full_name_raw":"TEST PERSON"}"""
        });
        dbContext.ImportBatches.Add(batch);
        await dbContext.SaveChangesAsync();

        return batch;
    }

    private static ImportRow NewRow(
        string batchId,
        string sheetName,
        int rowNumber,
        string stt,
        string? citizenIdNormalized)
    {
        return new ImportRow
        {
            ImportBatchId = batchId,
            SheetName = sheetName,
            RowNumber = rowNumber,
            Stt = stt,
            CitizenIdNormalized = citizenIdNormalized,
            RawJson = """{"full_name_raw":"TEST PERSON"}"""
        };
    }
}
