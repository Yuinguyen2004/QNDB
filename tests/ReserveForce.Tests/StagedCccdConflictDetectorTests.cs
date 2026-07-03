using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class StagedCccdConflictDetectorTests
{
    [Fact]
    public async Task CreatesPendingConflictWhenCitizenIdAlreadyExists()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var existing = await SeedPersonAsync(database.Context, "079123456789");
        var batch = await SeedRowAsync(database.Context, "079123456789");

        await new StagedCccdConflictDetector(database.Context).DetectAsync(batch.Id);

        var conflict = await database.Context.ImportConflicts.SingleAsync();
        Assert.Equal(batch.Id, conflict.ImportBatchId);
        Assert.Equal(existing.Id, conflict.ExistingQuanNhanId);
        Assert.Equal("CITIZEN_ID_EXISTS", conflict.ConflictType);
        Assert.Equal("PENDING", conflict.Status);
    }

    [Fact]
    public async Task PendingConflictPreventsCommit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await SeedPersonAsync(database.Context, "079123456789");
        var batch = await SeedRowAsync(database.Context, "079123456789");
        await new StagedCccdConflictDetector(database.Context).DetectAsync(batch.Id);

        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        Assert.Equal(1, await database.Context.QuanNhan.CountAsync());
        Assert.Equal("SKIPPED_CONFLICT", (await database.Context.ImportRows.SingleAsync()).CommitOutcome);
        Assert.Equal("IMPORTED", (await database.Context.ImportBatches.SingleAsync()).Status);
    }

    [Fact]
    public async Task NonConflictingRowStillCommits()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await SeedPersonAsync(database.Context, "079123456789");
        var batch = await SeedRowAsync(database.Context, "012345678901");
        await new StagedCccdConflictDetector(database.Context).DetectAsync(batch.Id);

        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        Assert.Equal(2, await database.Context.QuanNhan.CountAsync());
    }

    [Theory]
    [InlineData("KEEP_EXISTING")]
    [InlineData("SKIP_IMPORT_ROW")]
    public async Task ResolvedConflictActionsSkipConflictingRow(string action)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await SeedPersonAsync(database.Context, "079123456789");
        var batch = await SeedRowAsync(database.Context, "079123456789");
        batch.Rows.Add(new ImportRow
        {
            ImportBatchId = batch.Id,
            SheetName = "1.Thông tin chung",
            RowNumber = 9,
            Stt = "2",
            CitizenIdNormalized = "012345678901",
            RawJson = """{"full_name_raw":"NON CONFLICT"}"""
        });
        await database.Context.SaveChangesAsync();
        await new StagedCccdConflictDetector(database.Context).DetectAsync(batch.Id);
        var conflict = await database.Context.ImportConflicts.SingleAsync();

        await new MinimalConflictResolver(database.Context).ResolveAsync(conflict.Id, action);
        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        var resolved = await database.Context.ImportConflicts.SingleAsync();
        Assert.Equal("RESOLVED", resolved.Status);
        Assert.Equal(action, resolved.ResolvedAction);
        Assert.NotNull(resolved.ResolvedAt);
        Assert.Equal(2, await database.Context.QuanNhan.CountAsync());
        Assert.Contains(await database.Context.QuanNhan.ToListAsync(), person => person.CitizenIdNormalized == "012345678901");
    }

    [Fact]
    public async Task UpdateFromImportUpdatesExistingPersonAndAuditsDiff()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var existing = await SeedPersonAsync(database.Context, "079123456789");
        var batch = await SeedRowAsync(database.Context, "079123456789");
        await new StagedCccdConflictDetector(database.Context).DetectAsync(batch.Id);
        var conflict = await database.Context.ImportConflicts.SingleAsync();

        await new MinimalConflictResolver(database.Context).ResolveAsync(conflict.Id, "UPDATE_FROM_IMPORT");
        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        var person = await database.Context.QuanNhan.SingleAsync();
        Assert.Equal(existing.Id, person.Id);
        Assert.Equal("INCOMING", person.FullName);
        Assert.Equal("UPDATED", (await database.Context.ImportRows.SingleAsync()).CommitOutcome);

        var audit = await database.Context.AuditLogs.SingleAsync(log => log.Action == "PERSON_UPDATED");
        Assert.Equal("quan_nhan", audit.EntityType);
        Assert.Equal(existing.Id, audit.EntityId);
        Assert.Contains("full_name", audit.ChangedFieldsJson);
        Assert.Contains("EXISTING", audit.ChangedFieldsJson);
        Assert.Contains("INCOMING", audit.ChangedFieldsJson);
    }

    [Fact]
    public async Task RejectsUnsupportedConflictAction()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await SeedPersonAsync(database.Context, "079123456789");
        var batch = await SeedRowAsync(database.Context, "079123456789");
        await new StagedCccdConflictDetector(database.Context).DetectAsync(batch.Id);
        var conflict = await database.Context.ImportConflicts.SingleAsync();

        await Assert.ThrowsAsync<ArgumentException>(
            () => new MinimalConflictResolver(database.Context).ResolveAsync(conflict.Id, "DELETE_EXISTING"));
    }

    private static async Task<QuanNhan> SeedPersonAsync(ReserveForceDbContext dbContext, string citizenId)
    {
        var person = new QuanNhan
        {
            CitizenIdNormalized = citizenId,
            FullName = "EXISTING",
            FullNameNormalized = "EXISTING"
        };
        dbContext.QuanNhan.Add(person);
        await dbContext.SaveChangesAsync();
        return person;
    }

    private static async Task<ImportBatch> SeedRowAsync(ReserveForceDbContext dbContext, string citizenId)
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
            CitizenIdNormalized = citizenId,
            RawJson = """{"full_name_raw":"INCOMING"}"""
        });
        dbContext.ImportBatches.Add(batch);
        await dbContext.SaveChangesAsync();
        return batch;
    }
}
