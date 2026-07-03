using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class OfficialTemplateImportPipelineTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();

    [OfficialWorkbookFact]
    public async Task StageForReviewDoesNotCommitPersonnelOrCreateBackup()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var batch = await new OfficialTemplateImportPipeline(database.Context, backupDirectory)
                .StageForReviewAsync(WorkbookPath);

            var refreshed = await database.Context.ImportBatches.SingleAsync();
            Assert.Equal(batch.Id, refreshed.Id);
            Assert.Equal("PENDING", refreshed.Status);
            Assert.Equal(897, refreshed.TotalRows);
            Assert.True(refreshed.WarningRows > 0);
            Assert.True(refreshed.ErrorRows > 0);
            Assert.Equal(0, await database.Context.QuanNhan.CountAsync());
            Assert.Equal(0, await database.Context.ImportBackups.CountAsync());
            Assert.All(await database.Context.ImportRows.ToListAsync(), row => Assert.Null(row.CommitOutcome));
        }
        finally
        {
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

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

            var backupPath = Assert.Single(Directory.GetFiles(backupDirectory, "*.rfbackup"));
            var backup = await database.Context.ImportBackups.SingleAsync();
            Assert.Equal(batch.Id, backup.ImportBatchId);
            Assert.Equal(Path.GetFileName(backupPath), backup.BackupFileName);
            Assert.Equal(backupPath, backup.BackupPath);
            Assert.Equal(Sha256(backupPath), backup.BackupFileHash);
            Assert.Equal("BEFORE_IMPORT", backup.BackupType);

            var audits = (await database.Context.AuditLogs.ToListAsync())
                .OrderBy(log => log.CreatedAt)
                .ToList();
            Assert.Equal(["BACKUP_CREATED", "IMPORT_COMMITTED"], audits.Select(log => log.Action));
            Assert.Equal("import_backup", audits[0].EntityType);
            Assert.Equal(backup.Id, audits[0].EntityId);
            Assert.Equal($"Created BEFORE_IMPORT backup {backup.BackupFileName}.", audits[0].Summary);
            Assert.Equal("import_batch", audits[1].EntityType);
            Assert.Equal(batch.Id, audits[1].EntityId);
            Assert.Equal($"Imported {refreshed.SuccessRows} row(s), skipped {refreshed.SkippedRows} row(s).", audits[1].Summary);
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
        await using var backupContext = new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(backupPath));

        Assert.Equal(0, await backupContext.QuanNhan.CountAsync());
        Assert.Equal(897, await backupContext.ImportRows.CountAsync());
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
