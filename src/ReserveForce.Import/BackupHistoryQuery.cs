using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class BackupHistoryQuery(ReserveForceDbContext dbContext)
{
    public async Task<IReadOnlyList<ImportBackup>> ListNewestFirstAsync(CancellationToken cancellationToken = default)
    {
        return (await dbContext.ImportBackups.ToListAsync(cancellationToken))
            .OrderByDescending(backup => backup.CreatedAt)
            .ToList();
    }
}
