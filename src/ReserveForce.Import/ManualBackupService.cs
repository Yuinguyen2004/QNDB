using System.Security.Cryptography;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class ManualBackupService(ReserveForceDbContext dbContext, string? backupDirectory = null)
{
    public async Task<ImportBackup> CreateAsync(CancellationToken cancellationToken = default)
    {
        var backupPath = await new SqliteBackupCreator(dbContext, backupDirectory).CreateManualBackupAsync(cancellationToken);
        var backup = new ImportBackup
        {
            BackupFileName = Path.GetFileName(backupPath),
            BackupPath = backupPath,
            BackupFileHash = Sha256(backupPath),
            BackupType = "MANUAL"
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
