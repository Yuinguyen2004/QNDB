using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class BackupHistoryQuery(ReserveForceDbContext dbContext)
{
    public async Task<IReadOnlyList<ImportBackup>> ListNewestFirstAsync(
        string? backupType = null,
        int? limit = null,
        CancellationToken cancellationToken = default)
    {
        var backups = (await dbContext.ImportBackups.ToListAsync(cancellationToken))
            .Where(backup => backupType is null || backup.BackupType == backupType)
            .OrderByDescending(backup => backup.CreatedAt)
            .ToList();

        return limit is null
            ? backups
            : backups.Take(Math.Max(0, limit.Value)).ToList();
    }
}
