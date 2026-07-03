using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class PersonnelCrudService(ReserveForceDbContext dbContext)
{
    public async Task<QuanNhan> CreateAsync(
        string fullName,
        string? citizenId = null,
        string? sourceRawJson = null,
        CancellationToken cancellationToken = default)
    {
        var cleanName = CleanRequiredName(fullName);
        var normalizedCitizenId = NormalizeCitizenId(citizenId);
        var person = new QuanNhan
        {
            FullName = cleanName,
            FullNameNormalized = cleanName.ToUpperInvariant(),
            CitizenId = string.IsNullOrWhiteSpace(citizenId) ? null : citizenId.Trim(),
            CitizenIdNormalized = normalizedCitizenId,
            SourceRawJson = CleanOptionalJson(sourceRawJson)
        };
        dbContext.QuanNhan.Add(person);
        dbContext.AuditLogs.Add(new AuditLog
        {
            Action = "PERSON_CREATED",
            EntityType = "quan_nhan",
            EntityId = person.Id,
            Summary = $"Created personnel {person.FullName}."
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return person;
    }

    public async Task<QuanNhan> UpdateAsync(
        string id,
        string fullName,
        string? citizenId = null,
        string? sourceRawJson = null,
        CancellationToken cancellationToken = default)
    {
        var person = await dbContext.QuanNhan.SingleAsync(item => item.Id == id, cancellationToken);
        var cleanName = CleanRequiredName(fullName);
        var normalizedCitizenId = NormalizeCitizenId(citizenId);
        var changes = new Dictionary<string, object?>();

        if (person.FullName != cleanName)
        {
            changes["full_name"] = new { old = person.FullName, @new = cleanName };
            person.FullName = cleanName;
            person.FullNameNormalized = cleanName.ToUpperInvariant();
        }

        if (person.CitizenIdNormalized != normalizedCitizenId)
        {
            changes["citizen_id"] = new { old = Mask(person.CitizenIdNormalized), @new = Mask(normalizedCitizenId) };
            person.CitizenId = string.IsNullOrWhiteSpace(citizenId) ? null : citizenId.Trim();
            person.CitizenIdNormalized = normalizedCitizenId;
        }

        var cleanSourceRawJson = CleanOptionalJson(sourceRawJson);
        if (person.SourceRawJson != cleanSourceRawJson)
        {
            changes["source_raw_json"] = new { updated = true };
            person.SourceRawJson = cleanSourceRawJson;
        }

        person.UpdatedAt = DateTimeOffset.UtcNow;
        dbContext.AuditLogs.Add(new AuditLog
        {
            Action = "PERSON_UPDATED",
            EntityType = "quan_nhan",
            EntityId = person.Id,
            Summary = $"Updated personnel {person.FullName}.",
            ChangedFieldsJson = JsonSerializer.Serialize(changes)
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return person;
    }

    public async Task SoftDeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var person = await dbContext.QuanNhan.SingleAsync(item => item.Id == id, cancellationToken);
        if (person.DeletedAt is null)
        {
            person.DeletedAt = DateTimeOffset.UtcNow;
            person.UpdatedAt = DateTimeOffset.UtcNow;
        }

        dbContext.AuditLogs.Add(new AuditLog
        {
            Action = "PERSON_SOFT_DELETED",
            EntityType = "quan_nhan",
            EntityId = person.Id,
            Summary = $"Soft deleted personnel {person.FullName}."
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RestoreAsync(string id, CancellationToken cancellationToken = default)
    {
        var person = await dbContext.QuanNhan.SingleAsync(item => item.Id == id, cancellationToken);
        if (person.DeletedAt is not null)
        {
            person.DeletedAt = null;
            person.UpdatedAt = DateTimeOffset.UtcNow;
        }

        dbContext.AuditLogs.Add(new AuditLog
        {
            Action = "PERSON_RESTORED",
            EntityType = "quan_nhan",
            EntityId = person.Id,
            Summary = $"Restored personnel {person.FullName}."
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string CleanRequiredName(string fullName)
    {
        var clean = fullName.Trim();
        if (clean.Length == 0)
        {
            throw new ArgumentException("Full name is required.", nameof(fullName));
        }

        return clean;
    }

    private static string? NormalizeCitizenId(string? citizenId)
    {
        var normalized = QuanNhan.NormalizeCitizenId(citizenId);
        if (normalized is not null && normalized.Length != 12)
        {
            throw new ArgumentException("Citizen ID must contain exactly 12 digits.", nameof(citizenId));
        }

        return normalized;
    }

    private static string? CleanOptionalJson(string? sourceRawJson)
    {
        return string.IsNullOrWhiteSpace(sourceRawJson) ? null : sourceRawJson;
    }

    private static string Mask(string? citizenId)
    {
        if (string.IsNullOrWhiteSpace(citizenId))
        {
            return "Không có";
        }

        return $"****{citizenId[^4..]}";
    }
}
