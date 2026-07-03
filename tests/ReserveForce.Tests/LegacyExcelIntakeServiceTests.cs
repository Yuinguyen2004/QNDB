using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class LegacyExcelIntakeServiceTests
{
    [Fact]
    public async Task AnalyzesMapsAndStagesLegacyWorkbookWithMissingCitizenIdWarning()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var workbookPath = CreateLegacyWorkbook();
        var service = new LegacyExcelIntakeService(database.Context);

        var analysis = service.Analyze(workbookPath);
        var rows = service.ReadRows(workbookPath, new LegacyExcelMapping(
            analysis.SelectedSheet,
            analysis.HeaderRow,
            analysis.Suggestions.SttColumn,
            analysis.Suggestions.FullNameColumn,
            analysis.Suggestions.CitizenIdColumn,
            analysis.Suggestions.BirthColumn,
            analysis.Suggestions.CurrentAddressColumn,
            analysis.Suggestions.PhoneColumn,
            analysis.Suggestions.RankColumn,
            analysis.Suggestions.TitleColumn,
            analysis.Suggestions.FormerUnitColumn));
        var batch = await service.StageAsync(workbookPath, analysis.SelectedSheet, rows);

        Assert.Equal(4, analysis.HeaderRow);
        Assert.Equal(2, analysis.Suggestions.FullNameColumn);
        Assert.Equal(11, analysis.Suggestions.CurrentAddressColumn);
        Assert.Single(rows);
        Assert.Equal("LEGACY_EXCEL", batch.SourceType);
        Assert.Equal("Nguyen Van A", await database.Context.ImportRows.Select(row => ReadName(row.RawJson)).SingleAsync());
        var issue = await database.Context.DataQualityIssues.SingleAsync();
        Assert.Equal("WARNING", issue.Severity);
        Assert.Equal("MISSING_CCCD", issue.IssueCode);
    }

    [Fact]
    public async Task AnalyzeFallsBackWhenPreviousSheetDoesNotExist()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var workbookPath = CreateLegacyWorkbook();

        var analysis = new LegacyExcelIntakeService(database.Context)
            .Analyze(workbookPath, "1.Thông tin chung");

        Assert.Equal("1.DANH SÁCH TỔNG", analysis.SelectedSheet);
        Assert.Equal(4, analysis.HeaderRow);
    }

    [Fact]
    public async Task AnalyzeChoosesFirstVisibleSheet()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var workbookPath = CreateLegacyWorkbook(hiddenFirstSheet: true);

        var analysis = new LegacyExcelIntakeService(database.Context).Analyze(workbookPath, "ẨN");

        Assert.Equal("1.DANH SÁCH TỔNG", analysis.SelectedSheet);
        Assert.DoesNotContain("ẨN", analysis.Sheets);
    }

    [Fact]
    public async Task DetectsSoftDuplicateByNameBirthAndAddress()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "Nguyen Van A",
            FullNameNormalized = "NGUYEN VAN A",
            SourceRawJson = """
                            {"legacy_birth_raw":"1950","legacy_current_address_raw":"1 Test, phường Nhiêu Lộc"}
                            """
        });
        await database.Context.SaveChangesAsync();

        var workbookPath = CreateLegacyWorkbook();
        var service = new LegacyExcelIntakeService(database.Context);
        var analysis = service.Analyze(workbookPath);
        var rows = service.ReadRows(workbookPath, new LegacyExcelMapping(
            analysis.SelectedSheet,
            analysis.HeaderRow,
            analysis.Suggestions.SttColumn,
            analysis.Suggestions.FullNameColumn,
            analysis.Suggestions.CitizenIdColumn,
            analysis.Suggestions.BirthColumn,
            analysis.Suggestions.CurrentAddressColumn,
            analysis.Suggestions.PhoneColumn,
            analysis.Suggestions.RankColumn,
            analysis.Suggestions.TitleColumn,
            analysis.Suggestions.FormerUnitColumn));

        await service.StageAsync(workbookPath, analysis.SelectedSheet, rows);

        var conflict = await database.Context.ImportConflicts.SingleAsync();
        Assert.Equal("SOFT_DUPLICATE", conflict.ConflictType);
        Assert.Equal("PENDING", conflict.Status);
    }

    [Fact]
    public async Task CreateNewResolutionAllowsSoftDuplicateCommit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "Nguyen Van A",
            FullNameNormalized = "NGUYEN VAN A",
            SourceRawJson = """{"legacy_birth_raw":"1950","legacy_current_address_raw":"1 Test"}"""
        });
        var batch = new ImportBatch { SourceType = "LEGACY_EXCEL", Status = "PENDING" };
        batch.Rows.Add(new ImportRow
        {
            ImportBatchId = batch.Id,
            SheetName = "1.Thông tin chung",
            RowNumber = 5,
            RawJson = """
                      {"full_name_raw":"Nguyen Van A","legacy_birth_raw":"1950","legacy_current_address_raw":"1 Test"}
                      """
        });
        database.Context.ImportBatches.Add(batch);
        await database.Context.SaveChangesAsync();
        await new LegacySoftDuplicateDetector(database.Context).DetectAsync(batch.Id);

        var conflict = await database.Context.ImportConflicts.SingleAsync();
        await new MinimalConflictResolver(database.Context).ResolveAsync(conflict.Id, "CREATE_NEW");
        await new MinimalImportCommitter(database.Context).CommitAsync(batch.Id);

        Assert.Equal(2, await database.Context.QuanNhan.CountAsync());
    }

    private static string CreateLegacyWorkbook(bool hiddenFirstSheet = false)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        using var workbook = new XLWorkbook();
        if (hiddenFirstSheet)
        {
            workbook.Worksheets.Add("ẨN").Visibility = XLWorksheetVisibility.Hidden;
        }
        var sheet = workbook.Worksheets.Add("1.DANH SÁCH TỔNG");
        sheet.Cell(1, 1).Value = "PHỤ LỤC";
        sheet.Cell(4, 1).Value = "TT";
        sheet.Cell(4, 2).Value = "Họ và tên";
        sheet.Cell(4, 3).Value = "Năm sinh";
        sheet.Cell(4, 4).Value = "Cấp bậc";
        sheet.Cell(4, 6).Value = "Chức vụ";
        sheet.Cell(4, 7).Value = "Đơn vị trước khi nghỉ hưu";
        sheet.Cell(4, 11).Value = "Địa chỉ sau sát nhập";
        sheet.Cell(4, 15).Value = "Số điện thoại";
        sheet.Cell(5, 1).Value = "1. Đại tá:";
        sheet.Cell(6, 1).Value = 1;
        sheet.Cell(6, 2).Value = "Nguyen Van A";
        sheet.Cell(6, 3).Value = "1950";
        sheet.Cell(6, 4).Value = "Đại tá";
        sheet.Cell(6, 6).Value = "Trưởng phòng";
        sheet.Cell(6, 7).Value = "Đơn vị cũ";
        sheet.Cell(6, 11).Value = "1 Test, phường Nhiêu Lộc";
        sheet.Cell(6, 15).Value = "0900000000";
        workbook.SaveAs(path);
        return path;
    }

    private static string? ReadName(string rawJson)
    {
        using var document = System.Text.Json.JsonDocument.Parse(rawJson);
        return document.RootElement.GetProperty("full_name_raw").GetString();
    }
}
