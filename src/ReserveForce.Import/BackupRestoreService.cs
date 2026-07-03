using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class BackupRestoreService(
    ReserveForceDbContext dbContext,
    string? backupDirectory = null,
    string? passphrase = null)
{
    public async Task<BackupRestoreResult> RestoreAsync(
        string importBackupId,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.GetDbConnection() is not SqliteConnection destination)
        {
            throw new NotSupportedException("Only SQLite restore is supported.");
        }

        var restorePassphrase = passphrase ?? ReserveForceDbContextOptions.PassphraseFrom(destination);
        var preflight = await new BackupRestorePreflight(dbContext, restorePassphrase).CheckAsync(importBackupId, cancellationToken);
        if (!preflight.CanRestore)
        {
            return new BackupRestoreResult(false, preflight.Status, null);
        }

        var beforeRestore = await new ManualBackupService(dbContext, backupDirectory)
            .CreateBeforeRestoreAsync(cancellationToken);
        var backup = await dbContext.ImportBackups
            .AsNoTracking()
            .SingleAsync(item => item.Id == importBackupId, cancellationToken);
        var restoreSourceEvidence = new ImportBackup
        {
            Id = backup.Id,
            ImportBatchId = backup.ImportBatchId,
            BackupFileName = backup.BackupFileName,
            BackupPath = backup.BackupPath,
            BackupFileHash = backup.BackupFileHash,
            BackupType = backup.BackupType,
            CreatedAt = backup.CreatedAt
        };
        var beforeRestoreEvidence = new ImportBackup
        {
            Id = beforeRestore.Id,
            BackupFileName = beforeRestore.BackupFileName,
            BackupPath = beforeRestore.BackupPath,
            BackupFileHash = beforeRestore.BackupFileHash,
            BackupType = beforeRestore.BackupType,
            CreatedAt = beforeRestore.CreatedAt
        };

        var openedHere = destination.State != ConnectionState.Open;
        if (openedHere)
        {
            await destination.OpenAsync(cancellationToken);
        }

        try
        {
            await using var source = ReserveForceDbContextOptions.CreateSqliteConnection(
                backup.BackupPath,
                restorePassphrase,
                SqliteOpenMode.ReadOnly);
            await source.OpenAsync(cancellationToken);
            source.BackupDatabase(destination);
        }
        finally
        {
            if (openedHere)
            {
                await destination.CloseAsync();
            }
        }

        dbContext.ChangeTracker.Clear();
        if (!await dbContext.ImportBackups.AnyAsync(item => item.Id == restoreSourceEvidence.Id, cancellationToken))
        {
            dbContext.ImportBackups.Add(restoreSourceEvidence);
        }

        if (!await dbContext.ImportBackups.AnyAsync(item => item.Id == beforeRestoreEvidence.Id, cancellationToken))
        {
            dbContext.ImportBackups.Add(beforeRestoreEvidence);
        }

        dbContext.AuditLogs.Add(new AuditLog
        {
            Action = "RESTORE_COMPLETED",
            EntityType = "import_backup",
            EntityId = backup.Id,
            Summary = $"Restored database from backup {backup.BackupFileName}."
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        return new BackupRestoreResult(true, "RESTORED", beforeRestore.Id);
    }
}

public sealed record BackupRestoreResult(bool Restored, string Status, string? BeforeRestoreBackupId);
