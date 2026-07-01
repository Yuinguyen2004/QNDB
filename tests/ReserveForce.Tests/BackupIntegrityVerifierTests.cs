using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class BackupIntegrityVerifierTests
{
    [Fact]
    public async Task VerifiesMatchingBackupHash()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backup = await SeedBackupAsync(database.Context, "backup content");

        try
        {
            Assert.True(await new BackupIntegrityVerifier(database.Context).VerifyAsync(backup.Id));
        }
        finally
        {
            DeleteQuietly(backup.BackupPath);
        }
    }

    [Fact]
    public async Task RejectsModifiedBackupFile()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backup = await SeedBackupAsync(database.Context, "backup content");

        try
        {
            await File.AppendAllTextAsync(backup.BackupPath, "changed");

            Assert.False(await new BackupIntegrityVerifier(database.Context).VerifyAsync(backup.Id));
        }
        finally
        {
            DeleteQuietly(backup.BackupPath);
        }
    }

    [Fact]
    public async Task RejectsMissingBackupFile()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backup = await SeedBackupAsync(database.Context, "backup content");
        File.Delete(backup.BackupPath);

        Assert.False(await new BackupIntegrityVerifier(database.Context).VerifyAsync(backup.Id));
    }

    private static async Task<ImportBackup> SeedBackupAsync(ReserveForceDbContext dbContext, string content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.rfbackup");
        await File.WriteAllTextAsync(path, content);
        var backup = new ImportBackup
        {
            ImportBatchId = Guid.NewGuid().ToString(),
            BackupFileName = Path.GetFileName(path),
            BackupPath = path,
            BackupFileHash = Sha256(path),
            BackupType = "BEFORE_IMPORT"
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
