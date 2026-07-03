using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class BackupRestorePreflight(ReserveForceDbContext dbContext, string? passphrase = null)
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

        return await CheckFileAsync(backup.BackupPath, cancellationToken);
    }

    public async Task<BackupRestorePreflightResult> CheckFileAsync(
        string backupPath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(backupPath))
        {
            return new BackupRestorePreflightResult(false, "MISSING_FILE");
        }

        try
        {
            var sqliteConnection = (SqliteConnection)dbContext.Database.GetDbConnection();
            var restorePassphrase = passphrase ?? ReserveForceDbContextOptions.PassphraseFrom(sqliteConnection);
            await using var connection = ReserveForceDbContextOptions.CreateSqliteConnection(
                backupPath,
                restorePassphrase,
                SqliteOpenMode.ReadOnly);
            await connection.OpenAsync(cancellationToken);

            var version = await ReadSchemaVersionAsync(connection, cancellationToken);
            return version switch
            {
                null => new BackupRestorePreflightResult(false, "MISSING_SCHEMA"),
                > DatabaseSchemaMigrator.CurrentVersion => new BackupRestorePreflightResult(false, "UNSUPPORTED_SCHEMA"),
                _ => new BackupRestorePreflightResult(true, "OK")
            };
        }
        catch (SqliteException)
        {
            return new BackupRestorePreflightResult(false, "INVALID_SQLITE");
        }
    }

    private static async Task<int?> ReadSchemaVersionAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        await using var tableCommand = connection.CreateCommand();
        tableCommand.CommandText = """
            SELECT COUNT(*)
            FROM sqlite_master
            WHERE type = 'table' AND name = 'schema_metadata'
            """;
        var hasTable = (long)(await tableCommand.ExecuteScalarAsync(cancellationToken) ?? 0L) > 0;
        if (!hasTable)
        {
            return null;
        }

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT value
            FROM schema_metadata
            WHERE key = 'schema_version'
            """;

        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is null || !int.TryParse((string)value, out var version) ? null : version;
    }
}

public sealed record BackupRestorePreflightResult(bool CanRestore, string Status);
