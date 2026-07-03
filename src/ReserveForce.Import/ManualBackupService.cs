using System.Security.Cryptography;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class ManualBackupService(ReserveForceDbContext dbContext, string? backupDirectory = null)
{
    public async Task<ImportBackup> CreateAsync(CancellationToken cancellationToken = default)
    {
        return await CreateBackupAsync(
            creator => creator.CreateManualBackupAsync(cancellationToken),
            "MANUAL",
            cancellationToken);
    }

    public async Task<ImportBackup> CreateBeforeRestoreAsync(CancellationToken cancellationToken = default)
    {
        return await CreateBackupAsync(
            creator => creator.CreateBeforeRestoreBackupAsync(cancellationToken),
            "BEFORE_RESTORE",
            cancellationToken);
    }

    public async Task<ImportBackup> CreateBeforeMigrationAsync(CancellationToken cancellationToken = default)
    {
        return await CreateBackupAsync(
            creator => creator.CreateBeforeMigrationBackupAsync(cancellationToken),
            "BEFORE_MIGRATION",
            cancellationToken);
    }

    private async Task<ImportBackup> CreateBackupAsync(
        Func<SqliteBackupCreator, Task<string>> createBackup,
        string backupType,
        CancellationToken cancellationToken)
    {
        var backupPath = await createBackup(new SqliteBackupCreator(dbContext, backupDirectory));
        var backup = new ImportBackup
        {
            BackupFileName = Path.GetFileName(backupPath),
            BackupPath = backupPath,
            BackupFileHash = Sha256(backupPath),
            BackupType = backupType
        };
        dbContext.ImportBackups.Add(backup);
        await dbContext.SaveChangesAsync(cancellationToken);
        await new ImportAuditLogger(dbContext).LogBackupCreatedAsync(backup.Id, cancellationToken);
        return backup;
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
