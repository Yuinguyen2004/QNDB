namespace ReserveForce.Data;

public sealed class AuditLog
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? ActorUserId { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public string? EntityId { get; set; }
    public string? Summary { get; set; }
    public string? ChangedFieldsJson { get; set; }
    public string? PreviousHash { get; set; }
    public string? EntryHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
