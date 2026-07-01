using Microsoft.EntityFrameworkCore;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class ManualBackupServiceTests
{
    [Fact]
    public async Task CreatesManualBackupWithMetadataAuditAndValidHash()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var backup = await new ManualBackupService(database.Context, backupDirectory).CreateAsync();

            Assert.True(File.Exists(backup.BackupPath));
            Assert.StartsWith("manual-", backup.BackupFileName);
            Assert.Null(backup.ImportBatchId);
            Assert.Equal("MANUAL", backup.BackupType);
            Assert.True(await new BackupIntegrityVerifier(database.Context).VerifyAsync(backup.Id));

            var audit = await database.Context.AuditLogs.SingleAsync();
            Assert.Equal("BACKUP_CREATED", audit.Action);
            Assert.Equal("import_backup", audit.EntityType);
            Assert.Equal(backup.Id, audit.EntityId);
        }
        finally
        {
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task CreatesBeforeRestoreBackupWithMetadataAuditAndValidHash()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var backup = await new ManualBackupService(database.Context, backupDirectory).CreateBeforeRestoreAsync();

            Assert.True(File.Exists(backup.BackupPath));
            Assert.StartsWith("before-restore-", backup.BackupFileName);
            Assert.Null(backup.ImportBatchId);
            Assert.Equal("BEFORE_RESTORE", backup.BackupType);
            Assert.True(await new BackupIntegrityVerifier(database.Context).VerifyAsync(backup.Id));

            var audit = await database.Context.AuditLogs.SingleAsync();
            Assert.Equal("BACKUP_CREATED", audit.Action);
            Assert.Equal("import_backup", audit.EntityType);
            Assert.Equal(backup.Id, audit.EntityId);
        }
        finally
        {
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }
}
