using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class ImportAuditLogger(ReserveForceDbContext dbContext)
{
    public async Task LogBackupCreatedAsync(string importBackupId, CancellationToken cancellationToken = default)
    {
        var backup = await dbContext.ImportBackups.SingleAsync(
            item => item.Id == importBackupId,
            cancellationToken);

        dbContext.AuditLogs.Add(new AuditLog
        {
            Action = "BACKUP_CREATED",
            EntityType = "import_backup",
            EntityId = backup.Id,
            Summary = $"Created {backup.BackupType} backup {backup.BackupFileName}."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task LogCommittedAsync(string importBatchId, CancellationToken cancellationToken = default)
    {
        var batch = await dbContext.ImportBatches.SingleAsync(
            item => item.Id == importBatchId,
            cancellationToken);

        dbContext.AuditLogs.Add(new AuditLog
        {
            Action = "IMPORT_COMMITTED",
            EntityType = "import_batch",
            EntityId = batch.Id,
            Summary = $"Imported {batch.SuccessRows} row(s), skipped {batch.SkippedRows} row(s)."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
