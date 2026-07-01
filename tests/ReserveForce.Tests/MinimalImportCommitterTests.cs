using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class MinimalImportCommitterTests
{
    [Fact]
    public async Task CreatesPersonnelFromSheetOneStagedRows()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedRowAsync(database.Context, fullName: "NGUYEN VAN A", citizenId: "079123456789");

        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        var person = await database.Context.QuanNhan.SingleAsync();
        Assert.NotEqual("079123456789", person.Id);
        Assert.Equal("079123456789", person.CitizenIdNormalized);
        Assert.Equal("NGUYEN VAN A", person.FullName);
        Assert.Equal("NGUYEN VAN A", person.FullNameNormalized);
        Assert.Equal("CREATED", (await database.Context.ImportRows.SingleAsync()).CommitOutcome);
        Assert.Equal("IMPORTED", (await database.Context.ImportBatches.SingleAsync()).Status);
    }

    [Fact]
    public async Task AllowsRowsWithMissingCitizenIdWarning()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedRowAsync(database.Context, fullName: "NGUYEN VAN A", citizenId: null);
        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        var person = await database.Context.QuanNhan.SingleAsync();
        Assert.Null(person.CitizenIdNormalized);
        Assert.Equal("CREATED", (await database.Context.ImportRows.SingleAsync()).CommitOutcome);
        Assert.Equal("IMPORTED", (await database.Context.ImportBatches.SingleAsync()).Status);
    }

    [Fact]
    public async Task SkipsRowsWithErrorIssues()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedRowAsync(database.Context, fullName: "NGUYEN VAN A", citizenId: "123");
        await new StagedCccdQualityScanner(database.Context).ScanAsync(batch.Id);

        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        Assert.Equal(0, await database.Context.QuanNhan.CountAsync());
        Assert.Equal("SKIPPED_ERROR", (await database.Context.ImportRows.SingleAsync()).CommitOutcome);
        Assert.Equal("IMPORTED", (await database.Context.ImportBatches.SingleAsync()).Status);
    }

    [Fact]
    public async Task CommitsOnlySheetOneRows()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedRowAsync(database.Context, fullName: "NGUYEN VAN A", citizenId: "079123456789");
        batch.Rows.Add(new ImportRow
        {
            ImportBatchId = batch.Id,
            SheetName = "4.Thông tin đăng ký ngạch dự bị",
            RowNumber = 8,
            Stt = "1",
            CitizenIdNormalized = "079123456789",
            RawJson = RawJson("SHOULD NOT IMPORT", "079123456789")
        });
        await database.Context.SaveChangesAsync();

        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        Assert.Equal(1, await database.Context.QuanNhan.CountAsync());
        Assert.Equal("CREATED", (await database.Context.ImportRows.SingleAsync(row => row.SheetName == "1.Thông tin chung")).CommitOutcome);
        Assert.Null((await database.Context.ImportRows.SingleAsync(row => row.SheetName != "1.Thông tin chung")).CommitOutcome);
        Assert.Equal("IMPORTED", (await database.Context.ImportBatches.SingleAsync()).Status);
    }

    [Fact]
    public async Task DoesNotCommitRowsWithExistingOutcomeAgain()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedRowAsync(database.Context, fullName: "NGUYEN VAN A", citizenId: "079123456789");

        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);
        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        Assert.Equal(1, await database.Context.QuanNhan.CountAsync());
    }

    [Fact]
    public async Task RollsBackCommitWhenDatabaseWriteFails()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = await SeedRowAsync(database.Context, fullName: "NGUYEN VAN A", citizenId: "079123456789");
        batch.Rows.Add(new ImportRow
        {
            ImportBatchId = batch.Id,
            SheetName = "1.Thông tin chung",
            RowNumber = 9,
            Stt = "2",
            CitizenIdNormalized = "079123456789",
            RawJson = RawJson("NGUYEN VAN B", "079123456789")
        });
        await database.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateException>(() => new MinimalImportCommitter(database.Context).CommitAsync(batch.Id));
        database.Context.ChangeTracker.Clear();

        Assert.Equal(0, await database.Context.QuanNhan.CountAsync());
        Assert.All(await database.Context.ImportRows.ToListAsync(), row => Assert.Null(row.CommitOutcome));
        Assert.Equal("PENDING", (await database.Context.ImportBatches.SingleAsync()).Status);
    }

    private static async Task<ImportBatch> SeedRowAsync(
        ReserveForceDbContext dbContext,
        string fullName,
        string? citizenId)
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
            CitizenIdNormalized = QuanNhan.NormalizeCitizenId(citizenId),
            RawJson = RawJson(fullName, citizenId)
        });
        dbContext.ImportBatches.Add(batch);
        await dbContext.SaveChangesAsync();

        return batch;
    }

    private static string RawJson(string fullName, string? citizenId)
    {
        return JsonSerializer.Serialize(new
        {
            row_number = 8,
            stt = "1",
            citizen_id_raw = citizenId,
            full_name_raw = fullName
        });
    }
}
