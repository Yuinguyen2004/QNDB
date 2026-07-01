using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class OfficialTemplateStagerTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();

    [OfficialWorkbookFact]
    public async Task CreatesOneImportBatch()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await new OfficialTemplateStager(database.Context).StageAsync(WorkbookPath);

        var batch = await database.Context.ImportBatches.SingleAsync();
        Assert.Equal("OFFICIAL_TEMPLATE", batch.SourceType);
        Assert.Equal("PENDING", batch.Status);
    }

    [OfficialWorkbookFact]
    public async Task StagesRowsFromOfficialWorkbookSheets()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await new OfficialTemplateStager(database.Context).StageAsync(WorkbookPath);

        Assert.Equal(299, await database.Context.ImportRows.CountAsync(row => row.SheetName == "1.Thông tin chung"));
        Assert.Equal(299, await database.Context.ImportRows.CountAsync(row => row.SheetName == "4.Thông tin đăng ký ngạch dự bị"));
        Assert.Equal(299, await database.Context.ImportRows.CountAsync(row => row.SheetName == "5.Thông tin sắp xếp đơn vị DBĐV"));
    }

    [OfficialWorkbookFact]
    public async Task KeepsEmptyCitizenIdAsNullInStaging()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await new OfficialTemplateStager(database.Context).StageAsync(WorkbookPath);

        Assert.True(await database.Context.ImportRows.AnyAsync(row =>
            row.SheetName == "1.Thông tin chung" && row.CitizenIdNormalized == null));
    }

    [OfficialWorkbookFact]
    public async Task DoesNotWritePersonnelRecords()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await new OfficialTemplateStager(database.Context).StageAsync(WorkbookPath);

        Assert.Equal(0, await database.Context.QuanNhan.CountAsync());
    }

    [OfficialWorkbookFact]
    public async Task StagesMinimalFullNameNeededForCommit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await new OfficialTemplateStager(database.Context).StageAsync(WorkbookPath);

        var row = await database.Context.ImportRows.FirstAsync(row =>
            row.SheetName == "1.Thông tin chung" && row.RowNumber == 8);
        using var document = JsonDocument.Parse(row.RawJson);

        Assert.True(document.RootElement.TryGetProperty("full_name_raw", out var fullName));
        Assert.False(string.IsNullOrWhiteSpace(fullName.GetString()));
    }

}
