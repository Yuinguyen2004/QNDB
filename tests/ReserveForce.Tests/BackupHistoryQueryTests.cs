using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class BackupHistoryQueryTests
{
    [Fact]
    public async Task ListsBackupMetadataNewestFirstWithoutOpeningFiles()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var older = Backup("older.rfbackup", DateTimeOffset.UtcNow.AddMinutes(-5));
        var newer = Backup("newer.rfbackup", DateTimeOffset.UtcNow);
        database.Context.ImportBackups.AddRange(older, newer);
        await database.Context.SaveChangesAsync();

        var backups = await new BackupHistoryQuery(database.Context).ListNewestFirstAsync();

        Assert.Equal([newer.Id, older.Id], backups.Select(backup => backup.Id));
    }

    private static ImportBackup Backup(string fileName, DateTimeOffset createdAt)
    {
        return new ImportBackup
        {
            BackupFileName = fileName,
            BackupPath = Path.Combine(Path.GetTempPath(), fileName),
            BackupFileHash = "hash",
            BackupType = "MANUAL",
            CreatedAt = createdAt
        };
    }
}
