using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class BackupIntegrityVerifier(ReserveForceDbContext dbContext)
{
    public async Task<bool> VerifyAsync(string importBackupId, CancellationToken cancellationToken = default)
    {
        return (await CheckAsync(importBackupId, cancellationToken)).IsValid;
    }

    public async Task<BackupIntegrityResult> CheckAsync(string importBackupId, CancellationToken cancellationToken = default)
    {
        var backup = await dbContext.ImportBackups.SingleAsync(
            item => item.Id == importBackupId,
            cancellationToken);

        if (!File.Exists(backup.BackupPath))
        {
            return new BackupIntegrityResult(false, "MISSING_FILE");
        }

        using var stream = File.OpenRead(backup.BackupPath);
        var actualHash = Convert.ToHexString(SHA256.HashData(stream));
        return StringComparer.OrdinalIgnoreCase.Equals(backup.BackupFileHash, actualHash)
            ? new BackupIntegrityResult(true, "OK")
            : new BackupIntegrityResult(false, "HASH_MISMATCH");
    }
}

public sealed record BackupIntegrityResult(bool IsValid, string Status);
