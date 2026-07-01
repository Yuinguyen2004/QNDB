using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class BackupHistoryQuery(ReserveForceDbContext dbContext)
{
    public async Task<IReadOnlyList<ImportBackup>> ListNewestFirstAsync(
        string? backupType = null,
        CancellationToken cancellationToken = default)
    {
        return (await dbContext.ImportBackups.ToListAsync(cancellationToken))
            .Where(backup => backupType is null || backup.BackupType == backupType)
            .OrderByDescending(backup => backup.CreatedAt)
            .ToList();
    }
}
