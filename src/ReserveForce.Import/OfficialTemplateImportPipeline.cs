using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class OfficialTemplateImportPipeline(ReserveForceDbContext dbContext, string? backupDirectory = null)
{
    public async Task<ImportBatch> RunAsync(string workbookPath, CancellationToken cancellationToken = default)
    {
        var batch = await StageForReviewAsync(workbookPath, cancellationToken);
        await CommitReviewedAsync(batch.Id, cancellationToken);
        return batch;
    }

    public async Task<ImportBatch> StageForReviewAsync(string workbookPath, CancellationToken cancellationToken = default)
    {
        var batch = await new OfficialTemplateStager(dbContext).StageAsync(workbookPath, cancellationToken);
        await new StagedCccdQualityScanner(dbContext).ScanAsync(batch.Id, cancellationToken);
        await new StagedCccdConflictDetector(dbContext).DetectAsync(batch.Id, cancellationToken);
        await new ImportBatchSummaryRefresher(dbContext).RefreshAsync(batch.Id, cancellationToken);
        return batch;
    }

    public async Task<ImportBatch> CommitReviewedAsync(string importBatchId, CancellationToken cancellationToken = default)
    {
        var batch = await dbContext.ImportBatches.SingleAsync(
            item => item.Id == importBatchId,
            cancellationToken);
        if (batch.Status == "IMPORTED")
        {
            return batch;
        }

        var backupPath = await new SqliteBackupCreator(dbContext, backupDirectory).CreateBeforeImportBackupAsync(cancellationToken);
        var backup = new ImportBackup
        {
            ImportBatchId = batch.Id,
            BackupFileName = Path.GetFileName(backupPath),
            BackupPath = backupPath,
            BackupFileHash = Sha256(backupPath),
            BackupType = "BEFORE_IMPORT"
        };
        dbContext.ImportBackups.Add(backup);
        await dbContext.SaveChangesAsync(cancellationToken);
        await new ImportAuditLogger(dbContext).LogBackupCreatedAsync(backup.Id, cancellationToken);
        await new MinimalImportCommitter(dbContext).CommitAsync(batch.Id, cancellationToken);
        await new ImportBatchSummaryRefresher(dbContext).RefreshAsync(batch.Id, cancellationToken);
        await new ImportAuditLogger(dbContext).LogCommittedAsync(batch.Id, cancellationToken);
        return batch;
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
