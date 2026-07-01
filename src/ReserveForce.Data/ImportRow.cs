namespace ReserveForce.Data;

public sealed class ImportRow
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public required string ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }
    public required string SheetName { get; set; }
    public int RowNumber { get; set; }
    public string? Stt { get; set; }
    public string? CitizenIdNormalized { get; set; }
    public string? CommitOutcome { get; set; }
    public required string RawJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
