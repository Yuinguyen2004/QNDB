namespace ReserveForce.Data;

public sealed class DataQualityIssue
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? ImportBatchId { get; set; }
    public string? ImportRowId { get; set; }
    public required string Severity { get; set; }
    public required string IssueCode { get; set; }
    public string? FieldName { get; set; }
    public required string Message { get; set; }
    public string Status { get; set; } = "OPEN";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
