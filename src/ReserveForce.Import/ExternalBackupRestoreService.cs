using System.Security.Cryptography;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class ExternalBackupRestoreService(
    ReserveForceDbContext dbContext,
    string? backupDirectory = null)
{
    public async Task<BackupRestoreResult> RestoreFileAsync(
        string backupPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(backupPath))
        {
            return new BackupRestoreResult(false, "MISSING_FILE", null);
        }

        var fullPath = Path.GetFullPath(backupPath);
        var preflight = await new BackupRestorePreflight(dbContext).CheckFileAsync(fullPath, cancellationToken);
        if (!preflight.CanRestore)
        {
            return new BackupRestoreResult(false, preflight.Status, null);
        }

        var backup = new ImportBackup
        {
            BackupFileName = Path.GetFileName(fullPath),
            BackupPath = fullPath,
            BackupFileHash = Sha256(fullPath),
            BackupType = "EXTERNAL"
        };
        dbContext.ImportBackups.Add(backup);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await new BackupRestoreService(dbContext, backupDirectory).RestoreAsync(backup.Id, cancellationToken);
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
