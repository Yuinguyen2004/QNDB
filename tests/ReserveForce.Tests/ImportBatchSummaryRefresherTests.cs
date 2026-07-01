using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class ImportBatchSummaryRefresherTests
{
    [Fact]
    public async Task RefreshesMinimalBatchCounts()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context);
        var rows = batch.Rows.OrderBy(row => row.RowNumber).ToArray();
        rows[0].CommitOutcome = "CREATED";
        rows[1].CommitOutcome = "SKIPPED_ERROR";
        rows[2].CommitOutcome = "SKIPPED_CONFLICT";
        database.Context.DataQualityIssues.AddRange(
            NewIssue(batch.Id, rows[0].Id, "WARNING"),
            NewIssue(batch.Id, rows[1].Id, "ERROR"),
            NewIssue(batch.Id, rows[1].Id, "ERROR"));
        database.Context.ImportConflicts.Add(new ImportConflict
        {
            ImportBatchId = batch.Id,
            ImportRowId = rows[2].Id,
            ExistingQuanNhanId = "existing-person",
            ConflictType = "CITIZEN_ID_EXISTS",
            Status = "PENDING"
        });
        await database.Context.SaveChangesAsync();

        await new ImportBatchSummaryRefresher(database.Context).RefreshAsync(batch.Id);

        var refreshed = await database.Context.ImportBatches.SingleAsync();
        Assert.Equal(3, refreshed.TotalRows);
        Assert.Equal(1, refreshed.SuccessRows);
        Assert.Equal(1, refreshed.WarningRows);
        Assert.Equal(1, refreshed.ErrorRows);
        Assert.Equal(1, refreshed.ConflictRows);
        Assert.Equal(2, refreshed.SkippedRows);
    }

    [Fact]
    public async Task RefreshOverwritesStaleCounts()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedBatchAsync(database.Context);
        batch.TotalRows = 99;
        batch.SuccessRows = 99;
        batch.WarningRows = 99;
        batch.ErrorRows = 99;
        batch.ConflictRows = 99;
        batch.SkippedRows = 99;
        await database.Context.SaveChangesAsync();

        await new ImportBatchSummaryRefresher(database.Context).RefreshAsync(batch.Id);

        var refreshed = await database.Context.ImportBatches.SingleAsync();
        Assert.Equal(3, refreshed.TotalRows);
        Assert.Equal(0, refreshed.SuccessRows);
        Assert.Equal(0, refreshed.WarningRows);
        Assert.Equal(0, refreshed.ErrorRows);
        Assert.Equal(0, refreshed.ConflictRows);
        Assert.Equal(0, refreshed.SkippedRows);
    }

    private static async Task<ImportBatch> SeedBatchAsync(ReserveForceDbContext dbContext)
    {
        var batch = new ImportBatch
        {
            SourceType = "OFFICIAL_TEMPLATE",
            Status = "PENDING"
        };
        batch.Rows.AddRange([
            NewRow(batch.Id, rowNumber: 8),
            NewRow(batch.Id, rowNumber: 9),
            NewRow(batch.Id, rowNumber: 10)
        ]);
        dbContext.ImportBatches.Add(batch);
        await dbContext.SaveChangesAsync();
        return batch;
    }

    private static ImportRow NewRow(string batchId, int rowNumber)
    {
        return new ImportRow
        {
            ImportBatchId = batchId,
            SheetName = "1.Thông tin chung",
            RowNumber = rowNumber,
            RawJson = """{"full_name_raw":"TEST PERSON"}"""
        };
    }

    private static DataQualityIssue NewIssue(string batchId, string rowId, string severity)
    {
        return new DataQualityIssue
        {
            ImportBatchId = batchId,
            ImportRowId = rowId,
            Severity = severity,
            IssueCode = $"{severity}_TEST",
            Message = "Test issue."
        };
    }
}
