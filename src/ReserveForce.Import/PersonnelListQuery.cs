using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class PersonnelListQuery(ReserveForceDbContext dbContext)
{
    public async Task<IReadOnlyList<PersonnelListItem>> ListFirstAsync(
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var people = await dbContext.QuanNhan
            .Select(person => new
            {
                person.FullName,
                CitizenId = person.CitizenIdNormalized,
                person.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return people
            .OrderBy(person => person.CreatedAt)
            .Take(limit)
            .Select(person => new PersonnelListItem(
                person.FullName,
                MaskCitizenId(person.CitizenId),
                person.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd")))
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

public sealed record PersonnelListItem(string FullName, string MaskedCitizenId, string CreatedAt);
