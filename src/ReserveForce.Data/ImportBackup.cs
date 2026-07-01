namespace ReserveForce.Data;

public sealed class ImportBackup
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public required string ImportBatchId { get; set; }
    public required string BackupFileName { get; set; }
    public required string BackupPath { get; set; }
    public required string BackupFileHash { get; set; }
    public required string BackupType { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
