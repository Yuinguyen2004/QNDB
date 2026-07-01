using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class MinimalImportCommitter(ReserveForceDbContext dbContext)
{
    public async Task<int> CommitAsync(string importBatchId, CancellationToken cancellationToken = default)
    {
        var errorRowIds = await dbContext.DataQualityIssues
            .Where(issue => issue.ImportBatchId == importBatchId && issue.Severity == "ERROR")
            .Select(issue => issue.ImportRowId)
            .ToListAsync(cancellationToken);
        var errorRows = errorRowIds.Where(id => id is not null).ToHashSet();
        var conflictRowIds = await dbContext.ImportConflicts
            .Where(conflict =>
                importBatchId == conflict.ImportBatchId &&
                (conflict.Status == "PENDING" ||
                 conflict.ResolvedAction == "KEEP_EXISTING" ||
                 conflict.ResolvedAction == "SKIP_IMPORT_ROW"))
            .Select(conflict => conflict.ImportRowId)
            .ToListAsync(cancellationToken);
        var conflictRows = conflictRowIds.ToHashSet();

        var rows = await dbContext.ImportRows
            .Where(row => row.ImportBatchId == importBatchId && row.SheetName == "1.Thông tin chung")
            .ToListAsync(cancellationToken);
        var batch = await dbContext.ImportBatches.SingleAsync(
            item => item.Id == importBatchId,
            cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var row in rows.Where(row => row.CommitOutcome is null))
            {
                if (errorRows.Contains(row.Id))
                {
                    row.CommitOutcome = "SKIPPED_ERROR";
                    continue;
                }

                if (conflictRows.Contains(row.Id))
                {
                    row.CommitOutcome = "SKIPPED_CONFLICT";
                    continue;
                }

                var fullName = ReadFullName(row.RawJson);
                if (fullName is null)
                {
                    row.CommitOutcome = "SKIPPED_ERROR";
                    continue;
                }

                dbContext.QuanNhan.Add(new QuanNhan
                {
                    CitizenIdNormalized = row.CitizenIdNormalized,
                    FullName = fullName,
                    FullNameNormalized = fullName.ToUpperInvariant()
                });
                row.CommitOutcome = "CREATED";
            }

            if (rows.Count > 0 && rows.All(row => row.CommitOutcome is not null))
            {
                batch.Status = "IMPORTED";
            }

            var saved = await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return saved;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static string? ReadFullName(string rawJson)
    {
        using var document = JsonDocument.Parse(rawJson);
        return document.RootElement.TryGetProperty("full_name_raw", out var property)
            ? Clean(property.GetString())
            : null;
    }

    private static string? Clean(string? value)
    {
        var clean = (value ?? string.Empty).Trim();
        return clean.Length == 0 ? null : clean;
    }
}
