using System.Security.Cryptography;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class BackupRestorePreflightTests
{
    [Fact]
    public async Task AcceptsValidManualBackup()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var backup = await new ManualBackupService(database.Context, backupDirectory).CreateAsync();

            var result = await new BackupRestorePreflight(database.Context).CheckAsync(backup.Id);

            Assert.True(result.CanRestore);
            Assert.Equal("OK", result.Status);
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
    public async Task RejectsHashMismatchBeforeOpeningSqlite()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backup = await SeedBackupFileAsync(database.Context, "not sqlite", backupHash: "wrong");

        try
        {
            var result = await new BackupRestorePreflight(database.Context).CheckAsync(backup.Id);

            Assert.False(result.CanRestore);
            Assert.Equal("HASH_MISMATCH", result.Status);
        }
        finally
        {
            DeleteQuietly(backup.BackupPath);
        }
    }

    [Fact]
    public async Task RejectsInvalidSqliteFileAfterHashPasses()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backup = await SeedBackupFileAsync(database.Context, "not sqlite");

        try
        {
            var result = await new BackupRestorePreflight(database.Context).CheckAsync(backup.Id);

            Assert.False(result.CanRestore);
            Assert.Equal("INVALID_SQLITE", result.Status);
        }
        finally
        {
            DeleteQuietly(backup.BackupPath);
        }
    }

    [Fact]
    public async Task RejectsSqliteFileWithoutSchemaMarker()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.rfbackup");

        try
        {
            await using var context = new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(path));
            await context.Database.EnsureCreatedAsync();

            var result = await new BackupRestorePreflight(database.Context).CheckFileAsync(path);

            Assert.False(result.CanRestore);
            Assert.Equal("MISSING_SCHEMA", result.Status);
        }
        finally
        {
            DeleteQuietly(path);
        }
    }

    private static async Task<ImportBackup> SeedBackupFileAsync(
        ReserveForceDbContext dbContext,
        string content,
        string? backupHash = null)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.rfbackup");
        await File.WriteAllTextAsync(path, content);
        var backup = new ImportBackup
        {
            BackupFileName = Path.GetFileName(path),
            BackupPath = path,
            BackupFileHash = backupHash ?? Sha256(path),
            BackupType = "MANUAL"
        };
        dbContext.ImportBackups.Add(backup);
        await dbContext.SaveChangesAsync();
        return backup;
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static void DeleteQuietly(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
