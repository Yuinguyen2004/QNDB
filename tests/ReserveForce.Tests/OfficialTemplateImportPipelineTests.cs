using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class OfficialTemplateImportPipelineTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();

    [OfficialWorkbookFact]
    public async Task RunsCurrentMinimalOfficialTemplateImport()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var batch = await new OfficialTemplateImportPipeline(database.Context, backupDirectory).RunAsync(WorkbookPath);

            var refreshed = await database.Context.ImportBatches.SingleAsync();
            Assert.Equal(batch.Id, refreshed.Id);
            Assert.Equal("IMPORTED", refreshed.Status);
            Assert.Equal(897, refreshed.TotalRows);
            Assert.Equal(299, refreshed.SuccessRows + refreshed.SkippedRows);
            Assert.Equal(refreshed.SuccessRows, await database.Context.QuanNhan.CountAsync());
            Assert.Equal(refreshed.SuccessRows, await database.Context.ImportRows.CountAsync(row => row.CommitOutcome == "CREATED"));

            var audit = await database.Context.AuditLogs.SingleAsync();
            Assert.Equal("IMPORT_COMMITTED", audit.Action);
            Assert.Equal("import_batch", audit.EntityType);
            Assert.Equal(batch.Id, audit.EntityId);
            Assert.Equal($"Imported {refreshed.SuccessRows} row(s), skipped {refreshed.SkippedRows} row(s).", audit.Summary);

            var backupPath = Assert.Single(Directory.GetFiles(backupDirectory, "*.rfbackup"));
            var backup = await database.Context.ImportBackups.SingleAsync();
            Assert.Equal(batch.Id, backup.ImportBatchId);
            Assert.Equal(Path.GetFileName(backupPath), backup.BackupFileName);
            Assert.Equal(backupPath, backup.BackupPath);
            Assert.Equal(Sha256(backupPath), backup.BackupFileHash);
            Assert.Equal("BEFORE_IMPORT", backup.BackupType);
            await AssertBackupHasNoCommittedPersonnelAsync(backupPath);
        }
        finally
        {
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    private static async Task AssertBackupHasNoCommittedPersonnelAsync(string backupPath)
    {
        var options = new DbContextOptionsBuilder<ReserveForceDbContext>()
            .UseSqlite($"Data Source={backupPath}")
            .Options;
        await using var backupContext = new ReserveForceDbContext(options);

        Assert.Equal(0, await backupContext.QuanNhan.CountAsync());
        Assert.Equal(897, await backupContext.ImportRows.CountAsync());
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
