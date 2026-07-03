using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class EncryptedSqliteTests
{
    [Fact]
    public async Task EncryptedDatabaseRequiresPassphrase()
    {
        var path = TempDbPath();
        const string passphrase = "pilot-passphrase";

        try
        {
            await using (var context = new ReserveForceDbContext(
                             ReserveForceDbContextOptions.CreateSqlite(path, passphrase)))
            {
                await context.Database.EnsureCreatedAsync();
                context.QuanNhan.Add(new QuanNhan
                {
                    FullName = "Nguyen Van A",
                    FullNameNormalized = "nguyen van a"
                });
                await context.SaveChangesAsync();
            }

            await using (var context = new ReserveForceDbContext(
                             ReserveForceDbContextOptions.CreateSqlite(path, passphrase)))
            {
                Assert.Equal(1, await context.QuanNhan.CountAsync());
            }

            await AssertCannotOpenAsync(path, null);
            await AssertCannotOpenAsync(path, "wrong-passphrase");
        }
        finally
        {
            DeleteQuietly(path);
        }
    }

    [Fact]
    public async Task BackupFromEncryptedDatabaseStaysEncrypted()
    {
        var path = TempDbPath();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        const string passphrase = "pilot-passphrase";

        try
        {
            await using var context = new ReserveForceDbContext(
                ReserveForceDbContextOptions.CreateSqlite(path, passphrase));
            await context.Database.EnsureCreatedAsync();
            context.QuanNhan.Add(new QuanNhan
            {
                FullName = "Nguyen Van B",
                FullNameNormalized = "nguyen van b"
            });
            await context.SaveChangesAsync();

            var backupPath = await new SqliteBackupCreator(context, backupDirectory)
                .CreateManualBackupAsync();

            await AssertCannotOpenAsync(backupPath, null);
            await using var backupContext = new ReserveForceDbContext(
                ReserveForceDbContextOptions.CreateSqlite(backupPath, passphrase));
            Assert.Equal(1, await backupContext.QuanNhan.CountAsync());
        }
        finally
        {
            DeleteQuietly(path);
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    private static async Task AssertCannotOpenAsync(string path, string? passphrase)
    {
        await using var context = new ReserveForceDbContext(
            ReserveForceDbContextOptions.CreateSqlite(path, passphrase));
        await Assert.ThrowsAsync<SqliteException>(() => context.QuanNhan.CountAsync());
    }

    private static string TempDbPath()
    {
        return Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
    }

    private static void DeleteQuietly(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
