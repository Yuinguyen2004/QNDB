using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class PersonnelListQuery(ReserveForceDbContext dbContext)
{
    public Task<IReadOnlyList<PersonnelListItem>> ListFirstAsync(
        int limit,
        string? searchTerm,
        CancellationToken cancellationToken)
    {
        return ListFirstAsync(limit, searchTerm, missingCitizenIdOnly: false, citizenIdOnly: false, cancellationToken);
    }

    public async Task<IReadOnlyList<PersonnelListItem>> ListFirstAsync(
        int limit = 50,
        string? searchTerm = null,
        bool missingCitizenIdOnly = false,
        bool citizenIdOnly = false,
        CancellationToken cancellationToken = default)
    {
        var people = await dbContext.QuanNhan
            .Where(person => person.DeletedAt == null)
            .Select(person => new
            {
                person.FullName,
                CitizenId = person.CitizenIdNormalized,
                person.CreatedAt,
                person.Id,
                person.SourceRawJson
            })
            .ToListAsync(cancellationToken);

        var search = (searchTerm ?? string.Empty).Trim();
        if (search.Length > 0)
        {
            people = people
                .Where(person =>
                    person.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (person.CitizenId?.EndsWith(search, StringComparison.Ordinal) ?? false))
                .ToList();
        }

        if (missingCitizenIdOnly)
        {
            people = people
                .Where(person => string.IsNullOrWhiteSpace(person.CitizenId))
                .ToList();
        }
        else if (citizenIdOnly)
        {
            people = people
                .Where(person => !string.IsNullOrWhiteSpace(person.CitizenId))
                .ToList();
        }

        return people
            .OrderBy(person => person.CreatedAt)
            .Take(limit)
            .Select(person => new PersonnelListItem(
                person.Id,
                person.FullName,
                MaskCitizenId(person.CitizenId),
                person.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd"),
                person.SourceRawJson))
            .ToList();
    }

    private static string MaskCitizenId(string? citizenId)
    {
        if (string.IsNullOrWhiteSpace(citizenId))
        {
            return "Không có";
        }

        var lastFour = citizenId.Length <= 4 ? citizenId : citizenId[^4..];
        return $"****{lastFour}";
    }
}

public sealed record PersonnelListItem(
    string Id,
    string FullName,
    string MaskedCitizenId,
    string CreatedAt,
    string? SourceRawJson);
