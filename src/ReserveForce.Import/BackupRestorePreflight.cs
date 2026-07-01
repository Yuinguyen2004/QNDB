using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class BackupRestorePreflight(ReserveForceDbContext dbContext)
{
    public async Task<BackupRestorePreflightResult> CheckAsync(
        string importBackupId,
        CancellationToken cancellationToken = default)
    {
        var integrity = await new BackupIntegrityVerifier(dbContext).CheckAsync(importBackupId, cancellationToken);
        if (!integrity.IsValid)
        {
            return new BackupRestorePreflightResult(false, integrity.Status);
        }

        var backup = await dbContext.ImportBackups.SingleAsync(
            item => item.Id == importBackupId,
            cancellationToken);

        try
        {
            await using var connection = new SqliteConnection($"Data Source={backup.BackupPath};Mode=ReadOnly");
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT name FROM sqlite_master LIMIT 1";
            await command.ExecuteScalarAsync(cancellationToken);
            return new BackupRestorePreflightResult(true, "OK");
        }
        catch (SqliteException)
        {
            return new BackupRestorePreflightResult(false, "INVALID_SQLITE");
        }
    }
}

public sealed record BackupRestorePreflightResult(bool CanRestore, string Status);
