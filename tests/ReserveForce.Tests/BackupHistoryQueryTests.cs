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

    [Fact]
    public async Task FiltersBackupMetadataByType()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var manual = Backup("manual.rfbackup", DateTimeOffset.UtcNow, "MANUAL");
        var beforeImport = Backup("before-import.rfbackup", DateTimeOffset.UtcNow.AddMinutes(1), "BEFORE_IMPORT");
        database.Context.ImportBackups.AddRange(manual, beforeImport);
        await database.Context.SaveChangesAsync();

        var backups = await new BackupHistoryQuery(database.Context).ListNewestFirstAsync("MANUAL");

        var backup = Assert.Single(backups);
        Assert.Equal(manual.Id, backup.Id);
    }

    [Fact]
    public async Task LimitsBackupMetadataAfterTypeFilter()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var oldManual = Backup("old-manual.rfbackup", DateTimeOffset.UtcNow.AddMinutes(-10), "MANUAL");
        var newManual = Backup("new-manual.rfbackup", DateTimeOffset.UtcNow, "MANUAL");
        var beforeImport = Backup("before-import.rfbackup", DateTimeOffset.UtcNow.AddMinutes(5), "BEFORE_IMPORT");
        database.Context.ImportBackups.AddRange(oldManual, newManual, beforeImport);
        await database.Context.SaveChangesAsync();

        var backups = await new BackupHistoryQuery(database.Context).ListNewestFirstAsync("MANUAL", limit: 1);

        var backup = Assert.Single(backups);
        Assert.Equal(newManual.Id, backup.Id);
    }

    private static ImportBackup Backup(
        string fileName,
        DateTimeOffset createdAt,
        string backupType = "MANUAL")
    {
        return new ImportBackup
        {
            BackupFileName = fileName,
            BackupPath = Path.Combine(Path.GetTempPath(), fileName),
            BackupFileHash = "hash",
            BackupType = backupType,
            CreatedAt = createdAt
        };
    }
}
