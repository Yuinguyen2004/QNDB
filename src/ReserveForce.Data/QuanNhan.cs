namespace ReserveForce.Data;

public sealed class QuanNhan
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? CitizenId { get; set; }
    public string? CitizenIdNormalized { get; set; }
    public required string FullName { get; set; }
    public required string FullNameNormalized { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public static string? NormalizeCitizenId(string? citizenId)
    {
        var normalized = string.Concat((citizenId ?? string.Empty).Where(char.IsDigit));
        return normalized.Length == 0 ? null : normalized;
    }
}
