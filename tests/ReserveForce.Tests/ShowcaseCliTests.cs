using ReserveForce.Data;

namespace ReserveForce.Tests;

public sealed class ShowcaseCliTests
{
    [Fact]
    public async Task StatusPrintsExistingDatabaseSummary()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.ImportBatches.Add(new ImportBatch
        {
            SourceType = "OFFICIAL_TEMPLATE",
            Status = "IMPORTED",
            SuccessRows = 1,
            StartedAt = DateTimeOffset.UtcNow
        });
        await database.Context.SaveChangesAsync();

        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync(["status", "--database", database.Path]);

            Assert.Equal(0, exitCode);
            Assert.Contains("Tổng quan MVP", writer.ToString());
            Assert.Contains("Lô mới nhất: IMPORTED", writer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }
}
