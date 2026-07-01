using System.Security.Cryptography;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class OfficialTemplateImportPipeline(ReserveForceDbContext dbContext, string? backupDirectory = null)
{
    public async Task<ImportBatch> RunAsync(string workbookPath, CancellationToken cancellationToken = default)
    {
        var batch = await new OfficialTemplateStager(dbContext).StageAsync(workbookPath, cancellationToken);
        await new StagedCccdQualityScanner(dbContext).ScanAsync(batch.Id, cancellationToken);
        await new StagedCccdConflictDetector(dbContext).DetectAsync(batch.Id, cancellationToken);
        var backupPath = await new SqliteBackupCreator(dbContext, backupDirectory).CreateBeforeImportBackupAsync(cancellationToken);
        dbContext.ImportBackups.Add(new ImportBackup
        {
            ImportBatchId = batch.Id,
            BackupFileName = Path.GetFileName(backupPath),
            BackupPath = backupPath,
            BackupFileHash = Sha256(backupPath),
            BackupType = "BEFORE_IMPORT"
        });
        await dbContext.SaveChangesAsync(cancellationToken);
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
