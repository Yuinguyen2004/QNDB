using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class SqliteBackupCreator(
    ReserveForceDbContext dbContext,
    string? backupDirectory = null,
    string? passphrase = null)
{
    public async Task<string> CreateBeforeImportBackupAsync(CancellationToken cancellationToken = default)
    {
        return await CreateBackupAsync("before-import", cancellationToken);
    }

    public async Task<string> CreateManualBackupAsync(CancellationToken cancellationToken = default)
    {
        return await CreateBackupAsync("manual", cancellationToken);
    }

    public async Task<string> CreateBeforeRestoreBackupAsync(CancellationToken cancellationToken = default)
    {
        return await CreateBackupAsync("before-restore", cancellationToken);
    }

    public async Task<string> CreateBeforeMigrationBackupAsync(CancellationToken cancellationToken = default)
    {
        return await CreateBackupAsync("before-migration", cancellationToken);
    }

    private async Task<string> CreateBackupAsync(string filePrefix, CancellationToken cancellationToken)
    {
        if (dbContext.Database.GetDbConnection() is not SqliteConnection source)
        {
            throw new NotSupportedException("Only SQLite backup is supported.");
        }

        var destinationPath = BackupPath(source.DataSource, filePrefix);
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);

        var openedHere = source.State != ConnectionState.Open;
        if (openedHere)
        {
            await source.OpenAsync(cancellationToken);
        }

        try
        {
            var backupPassphrase = passphrase ?? ReserveForceDbContextOptions.PassphraseFrom(source);
            await using var destination = ReserveForceDbContextOptions.CreateSqliteConnection(destinationPath, backupPassphrase);
            await destination.OpenAsync(cancellationToken);
            source.BackupDatabase(destination);
        }
        finally
        {
            if (openedHere)
            {
                await source.CloseAsync();
            }
        }

        return destinationPath;
    }

    private string BackupPath(string sourcePath, string filePrefix)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || sourcePath == ":memory:")
        {
            throw new NotSupportedException("SQLite backup requires a file-backed database.");
        }

        var directory = backupDirectory ?? Path.Combine(Path.GetDirectoryName(sourcePath)!, "backups");
        var fileName = $"{filePrefix}-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}.rfbackup";
        return Path.Combine(directory, fileName);
    }
}
