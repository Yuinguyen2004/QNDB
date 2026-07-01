using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class StagedCccdConflictDetector(ReserveForceDbContext dbContext)
{
    public async Task<int> DetectAsync(string importBatchId, CancellationToken cancellationToken = default)
    {
        var oldConflicts = dbContext.ImportConflicts
            .Where(conflict => conflict.ImportBatchId == importBatchId);
        dbContext.ImportConflicts.RemoveRange(oldConflicts);

        var rows = await dbContext.ImportRows
            .Where(row => row.ImportBatchId == importBatchId && row.CitizenIdNormalized != null)
            .ToListAsync(cancellationToken);
        var citizenIds = rows
            .Select(row => row.CitizenIdNormalized)
            .Where(citizenId => citizenId is not null)
            .Distinct()
            .ToArray();
        var existingPeople = await dbContext.QuanNhan
            .Where(person => person.CitizenIdNormalized != null && citizenIds.Contains(person.CitizenIdNormalized))
            .ToDictionaryAsync(person => person.CitizenIdNormalized!, cancellationToken);

        foreach (var row in rows)
        {
            if (row.CitizenIdNormalized is not null &&
                existingPeople.TryGetValue(row.CitizenIdNormalized, out var existingPerson))
            {
                dbContext.ImportConflicts.Add(new ImportConflict
                {
                    ImportBatchId = row.ImportBatchId,
                    ImportRowId = row.Id,
                    ExistingQuanNhanId = existingPerson.Id,
                    ConflictType = "CITIZEN_ID_EXISTS",
                    Status = "PENDING"
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await dbContext.ImportConflicts
            .CountAsync(conflict => conflict.ImportBatchId == importBatchId, cancellationToken);
    }
}
