using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class ImportBatchSummaryRefresher(ReserveForceDbContext dbContext)
{
    public async Task RefreshAsync(string importBatchId, CancellationToken cancellationToken = default)
    {
        var batch = await dbContext.ImportBatches.SingleAsync(
            item => item.Id == importBatchId,
            cancellationToken);

        batch.TotalRows = await dbContext.ImportRows
            .CountAsync(row => row.ImportBatchId == importBatchId, cancellationToken);
        batch.SuccessRows = await dbContext.ImportRows
            .CountAsync(row =>
                row.ImportBatchId == importBatchId &&
                (row.CommitOutcome == "CREATED" || row.CommitOutcome == "UPDATED"),
                cancellationToken);
        batch.WarningRows = await CountIssueRowsAsync(importBatchId, "WARNING", cancellationToken);
        batch.ErrorRows = await CountIssueRowsAsync(importBatchId, "ERROR", cancellationToken);
        batch.ConflictRows = await dbContext.ImportConflicts
            .Where(conflict => conflict.ImportBatchId == importBatchId && conflict.Status == "PENDING")
            .Select(conflict => conflict.ImportRowId)
            .Distinct()
            .CountAsync(cancellationToken);
        batch.SkippedRows = await dbContext.ImportRows
            .CountAsync(row =>
                row.ImportBatchId == importBatchId &&
                row.CommitOutcome != null &&
                row.CommitOutcome.StartsWith("SKIPPED_"), cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<int> CountIssueRowsAsync(
        string importBatchId,
        string severity,
        CancellationToken cancellationToken)
    {
        return await dbContext.DataQualityIssues
            .Where(issue =>
                issue.ImportBatchId == importBatchId &&
                issue.ImportRowId != null &&
                issue.Severity == severity)
            .Select(issue => issue.ImportRowId)
            .Distinct()
            .CountAsync(cancellationToken);
    }
}
