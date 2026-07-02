using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class BackupRestoreServiceTests
{
    [Fact]
    public async Task RestoresVerifiedBackupIntoCurrentDatabase()
    {
        await using var current = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.rfbackup");

        try
        {
            current.Context.QuanNhan.Add(Person("CURRENT PERSON"));
            await current.Context.SaveChangesAsync();
            await CreateSourceBackupAsync(sourcePath, "RESTORED PERSON");
            var backup = new ImportBackup
            {
                BackupFileName = Path.GetFileName(sourcePath),
                BackupPath = sourcePath,
                BackupFileHash = Sha256(sourcePath),
                BackupType = "MANUAL"
            };
            current.Context.ImportBackups.Add(backup);
            await current.Context.SaveChangesAsync();

            var result = await new BackupRestoreService(current.Context, backupDirectory).RestoreAsync(backup.Id);

            Assert.True(result.Restored);
            Assert.Equal("RESTORED", result.Status);
            Assert.NotNull(result.BeforeRestoreBackupId);
            var person = await current.Context.QuanNhan.SingleAsync();
            Assert.Equal("RESTORED PERSON", person.FullName);
            Assert.Single(Directory.GetFiles(backupDirectory, "before-restore-*.rfbackup"));

            var beforeRestore = await current.Context.ImportBackups.SingleAsync(item => item.Id == result.BeforeRestoreBackupId);
            Assert.Equal("BEFORE_RESTORE", beforeRestore.BackupType);
            Assert.True(File.Exists(beforeRestore.BackupPath));

            var audit = await current.Context.AuditLogs.SingleAsync(item => item.Action == "RESTORE_COMPLETED");
            Assert.Equal("import_backup", audit.EntityType);
            Assert.Equal(backup.Id, audit.EntityId);
        }
        finally
        {
            File.Delete(sourcePath);
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    private static async Task CreateSourceBackupAsync(string path, string fullName)
    {
        var options = new DbContextOptionsBuilder<ReserveForceDbContext>()
            .UseSqlite($"Data Source={path}")
            .Options;
        await using var context = new ReserveForceDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.QuanNhan.Add(Person(fullName));
        await context.SaveChangesAsync();
    }

    private static QuanNhan Person(string fullName)
    {
        return new QuanNhan
        {
            FullName = fullName,
            FullNameNormalized = fullName
        };
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
