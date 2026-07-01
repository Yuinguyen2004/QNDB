namespace ReserveForce.Data;

public sealed class ImportConflict
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public required string ImportBatchId { get; set; }
    public required string ImportRowId { get; set; }
    public required string ExistingQuanNhanId { get; set; }
    public required string ConflictType { get; set; }
    public required string Status { get; set; }
    public string? ResolvedAction { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
