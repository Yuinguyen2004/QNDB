namespace ReserveForce.Data;

public sealed class ImportBatch
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public required string SourceType { get; set; }
    public required string Status { get; set; }
    public int TotalRows { get; set; }
    public int SuccessRows { get; set; }
    public int WarningRows { get; set; }
    public int ErrorRows { get; set; }
    public int ConflictRows { get; set; }
    public int SkippedRows { get; set; }
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ImportRow> Rows { get; set; } = [];
}
