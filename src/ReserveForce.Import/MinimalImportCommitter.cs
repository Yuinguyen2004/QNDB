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
        var updateConflicts = await dbContext.ImportConflicts
            .Where(conflict =>
                importBatchId == conflict.ImportBatchId &&
                conflict.Status == "RESOLVED" &&
                conflict.ResolvedAction == "UPDATE_FROM_IMPORT")
            .ToDictionaryAsync(conflict => conflict.ImportRowId, cancellationToken);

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

                if (updateConflicts.TryGetValue(row.Id, out var updateConflict))
                {
                    var existing = await dbContext.QuanNhan.SingleAsync(
                        person => person.Id == updateConflict.ExistingQuanNhanId,
                        cancellationToken);
                    var changedFields = new Dictionary<string, object?>();
                    if (existing.FullName != fullName)
                    {
                        changedFields["full_name"] = new
                        {
                            old = existing.FullName,
                            @new = fullName
                        };
                        existing.FullName = fullName;
                        existing.FullNameNormalized = fullName.ToUpperInvariant();
                        existing.UpdatedAt = DateTimeOffset.UtcNow;
                    }
                    existing.SourceRawJson = row.RawJson;

                    dbContext.AuditLogs.Add(new AuditLog
                    {
                        Action = "PERSON_UPDATED",
                        EntityType = "quan_nhan",
                        EntityId = existing.Id,
                        Summary = $"Updated personnel from import row {row.RowNumber}.",
                        ChangedFieldsJson = JsonSerializer.Serialize(changedFields)
                    });
                    row.CommitOutcome = "UPDATED";
                    continue;
                }

                dbContext.QuanNhan.Add(new QuanNhan
                {
                    CitizenIdNormalized = row.CitizenIdNormalized,
                    FullName = fullName,
                    FullNameNormalized = fullName.ToUpperInvariant(),
                    SourceRawJson = row.RawJson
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
