using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class BackupRestoreService(ReserveForceDbContext dbContext, string? backupDirectory = null)
{
    public async Task<BackupRestoreResult> RestoreAsync(
        string importBackupId,
        CancellationToken cancellationToken = default)
    {
        var preflight = await new BackupRestorePreflight(dbContext).CheckAsync(importBackupId, cancellationToken);
        if (!preflight.CanRestore)
        {
            return new BackupRestoreResult(false, preflight.Status, null);
        }

        var beforeRestore = await new ManualBackupService(dbContext, backupDirectory)
            .CreateBeforeRestoreAsync(cancellationToken);
        var backup = await dbContext.ImportBackups
            .AsNoTracking()
            .SingleAsync(item => item.Id == importBackupId, cancellationToken);

        if (dbContext.Database.GetDbConnection() is not SqliteConnection destination)
        {
            throw new NotSupportedException("Only SQLite restore is supported.");
        }

        var openedHere = destination.State != ConnectionState.Open;
        if (openedHere)
        {
            await destination.OpenAsync(cancellationToken);
        }

        try
        {
            await using var source = new SqliteConnection($"Data Source={backup.BackupPath};Mode=ReadOnly");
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
        return new BackupRestoreResult(true, "RESTORED", beforeRestore.Id);
    }
}

public sealed record BackupRestoreResult(bool Restored, string Status, string? BeforeRestoreBackupId);
