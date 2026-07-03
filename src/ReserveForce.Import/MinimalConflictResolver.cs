using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class MinimalConflictResolver(ReserveForceDbContext dbContext)
{
    private static readonly string[] SupportedActions = ["KEEP_EXISTING", "SKIP_IMPORT_ROW", "UPDATE_FROM_IMPORT", "CREATE_NEW"];

    public async Task ResolveAsync(string conflictId, string action, CancellationToken cancellationToken = default)
    {
        if (!SupportedActions.Contains(action))
        {
            throw new ArgumentException("Unsupported conflict action.", nameof(action));
        }

        var conflict = await dbContext.ImportConflicts.SingleAsync(
            item => item.Id == conflictId,
            cancellationToken);

        conflict.Status = "RESOLVED";
        conflict.ResolvedAction = action;
        conflict.ResolvedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
