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

    [Fact]
    public async Task RestoresExternalBackupFileAfterPreflight()
    {
        await using var current = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.rfbackup");

        try
        {
            current.Context.QuanNhan.Add(Person("CURRENT PERSON"));
            await current.Context.SaveChangesAsync();
            await CreateSourceBackupAsync(sourcePath, "EXTERNAL RESTORED PERSON");

            var result = await new ExternalBackupRestoreService(current.Context, backupDirectory)
                .RestoreFileAsync(sourcePath);

            Assert.True(result.Restored);
            Assert.Equal("RESTORED", result.Status);
            Assert.NotNull(result.BeforeRestoreBackupId);
            Assert.Equal("EXTERNAL RESTORED PERSON", (await current.Context.QuanNhan.SingleAsync()).FullName);
            Assert.Contains(current.Context.ImportBackups, item => item.BackupType == "EXTERNAL" && item.BackupPath == sourcePath);
            Assert.Contains(current.Context.ImportBackups, item => item.BackupType == "BEFORE_RESTORE");
            Assert.Contains(current.Context.AuditLogs, item => item.Action == "RESTORE_COMPLETED");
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

    [Fact]
    public async Task RestoresEncryptedExternalBackupFileAfterPreflight()
    {
        const string passphrase = "test-passphrase";
        var currentPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.rfbackup");
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            await using var current = new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(currentPath, passphrase));
            await new DatabaseSchemaMigrator(current).MigrateAsync();
            current.QuanNhan.Add(Person("CURRENT ENCRYPTED PERSON"));
            await current.SaveChangesAsync();
            await CreateSourceBackupAsync(sourcePath, "RESTORED ENCRYPTED PERSON", passphrase);

            var result = await new ExternalBackupRestoreService(current, backupDirectory)
                .RestoreFileAsync(sourcePath);

            Assert.True(result.Restored);
            Assert.Equal("RESTORED", result.Status);
            Assert.Equal("RESTORED ENCRYPTED PERSON", (await current.QuanNhan.SingleAsync()).FullName);
        }
        finally
        {
            DeleteSqliteFiles(currentPath);
            DeleteSqliteFiles(sourcePath);
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task RejectsEncryptedExternalBackupWithWrongPassphraseBeforeMutation()
    {
        const string currentPassphrase = "current-passphrase";
        var currentPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.rfbackup");

        try
        {
            await using var current = new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(currentPath, currentPassphrase));
            await new DatabaseSchemaMigrator(current).MigrateAsync();
            current.QuanNhan.Add(Person("CURRENT ENCRYPTED PERSON"));
            await current.SaveChangesAsync();
            await CreateSourceBackupAsync(sourcePath, "RESTORED ENCRYPTED PERSON", "other-passphrase");

            var result = await new ExternalBackupRestoreService(current)
                .RestoreFileAsync(sourcePath);

            Assert.False(result.Restored);
            Assert.Equal("INVALID_SQLITE", result.Status);
            Assert.Equal("CURRENT ENCRYPTED PERSON", (await current.QuanNhan.SingleAsync()).FullName);
        }
        finally
        {
            DeleteSqliteFiles(currentPath);
            DeleteSqliteFiles(sourcePath);
        }
    }

    private static async Task CreateSourceBackupAsync(string path, string fullName, string? passphrase = null)
    {
        await using var context = new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(path, passphrase));
        await new DatabaseSchemaMigrator(context).MigrateAsync();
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

    private static void DeleteSqliteFiles(string path)
    {
        File.Delete(path);
        File.Delete($"{path}-wal");
        File.Delete($"{path}-shm");
    }
}
