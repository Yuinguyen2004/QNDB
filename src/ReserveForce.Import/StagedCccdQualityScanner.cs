using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class StagedCccdQualityScanner(ReserveForceDbContext dbContext)
{
    public async Task<int> ScanAsync(string importBatchId, CancellationToken cancellationToken = default)
    {
        var oldIssues = dbContext.DataQualityIssues
            .Where(issue => issue.ImportBatchId == importBatchId);
        dbContext.DataQualityIssues.RemoveRange(oldIssues);

        var rows = await dbContext.ImportRows
            .Where(row => row.ImportBatchId == importBatchId)
            .ToListAsync(cancellationToken);

        foreach (var row in rows)
        {
            var issue = CreateIssue(row);
            if (issue is not null)
            {
                dbContext.DataQualityIssues.Add(issue);
            }

            if (row.SheetName == "1.Thông tin chung" && ReadFullName(row.RawJson) is null)
            {
                dbContext.DataQualityIssues.Add(NewIssue(row, "ERROR", "MISSING_FULL_NAME", "Thiếu họ và tên."));
            }
        }

        var duplicateRows = rows
            .Where(row => row.SheetName == "1.Thông tin chung" && row.CitizenIdNormalized?.Length == 12)
            .GroupBy(row => row.CitizenIdNormalized)
            .Where(group => group.Count() > 1)
            .SelectMany(group => group);
        foreach (var row in duplicateRows)
        {
            dbContext.DataQualityIssues.Add(NewIssue(row, "ERROR", "DUPLICATE_CCCD", "CCCD bị trùng trong file import."));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await dbContext.DataQualityIssues
            .CountAsync(issue => issue.ImportBatchId == importBatchId, cancellationToken);
    }

    private static DataQualityIssue? CreateIssue(ImportRow row)
    {
        if (row.CitizenIdNormalized is null)
        {
            return NewIssue(row, "WARNING", "MISSING_CCCD", "Thiếu CCCD.");
        }

        return row.CitizenIdNormalized.Length == 12
            ? null
            : NewIssue(row, "ERROR", "INVALID_CCCD", "CCCD không đúng 12 chữ số.");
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

    private static DataQualityIssue NewIssue(ImportRow row, string severity, string issueCode, string message)
    {
        return new DataQualityIssue
        {
            ImportBatchId = row.ImportBatchId,
            ImportRowId = row.Id,
            Severity = severity,
            IssueCode = issueCode,
            FieldName = "citizen_id",
            Message = message
        };
    }
}
