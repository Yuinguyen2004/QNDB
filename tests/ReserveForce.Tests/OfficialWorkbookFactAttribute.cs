namespace ReserveForce.Tests;

public sealed class OfficialWorkbookFactAttribute : FactAttribute
{
    public OfficialWorkbookFactAttribute()
    {
        if (!OfficialWorkbookFixture.Exists())
        {
            Skip = $"Requires local {OfficialWorkbookFixture.FileName}.";
        }
    }
}

internal static class OfficialWorkbookFixture
{
    public const string FileName = "QNDB_đợt_2_final.xlsx";

    public static bool Exists() => TryFindPath() is not null;

    public static string GetPath() =>
        TryFindPath() ?? throw new FileNotFoundException($"Could not find {FileName} from {AppContext.BaseDirectory}.");

    private static string? TryFindPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, FileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
