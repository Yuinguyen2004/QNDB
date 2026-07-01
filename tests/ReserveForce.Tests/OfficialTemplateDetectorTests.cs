using ReserveForce.Template;
using System.Security.Cryptography;

namespace ReserveForce.Tests;

public sealed class OfficialTemplateDetectorTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();

    [OfficialWorkbookFact]
    public void DetectsOfficialTemplate()
    {
        Assert.True(OfficialTemplateDetector.IsOfficialTemplate(WorkbookPath));
    }

    [OfficialWorkbookFact]
    public void PreservesExpectedSheetContract()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);

        Assert.Equal(OfficialTemplateDetector.ExpectedSheetNames, inspection.SheetNames);
        Assert.Equal(ClosedXML.Excel.XLWorksheetVisibility.Hidden, inspection.Sheet("DuLieuThamChieu").Visibility);
        Assert.Equal(ClosedXML.Excel.XLWorksheetVisibility.Hidden, inspection.Sheet("DataSelect").Visibility);
    }

    [OfficialWorkbookFact]
    public void TracksSttAlignmentWhenCitizenIdIsMissing()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);

        Assert.True(OfficialTemplateDetector.HasAlignedSttRows(inspection));
        Assert.Equal(299, inspection.Sheet("1.Thông tin chung").DataRowsWithStt);
        Assert.Equal(156, inspection.Sheet("1.Thông tin chung").DataRowsWithCitizenId);
        Assert.True(inspection.Sheet("1.Thông tin chung").DataRowsWithStt > inspection.Sheet("1.Thông tin chung").DataRowsWithCitizenId);
    }

    [OfficialWorkbookFact]
    public void TracksHiddenColumnsAndValidationRanges()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);
        var general = inspection.Sheet("1.Thông tin chung");

        Assert.Contains("D", general.HiddenColumns);
        Assert.Contains("H", general.HiddenColumns);
        Assert.True(general.DataValidationCount > 0);
        Assert.True(general.MergedRangeCount > 0);
    }

    [OfficialWorkbookFact]
    public void ExtractsRowSixAndSevenColumnHeaders()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);
        var general = inspection.Sheet("1.Thông tin chung");

        Assert.Equal("STT", general.Headers.Single(header => header.ColumnLetter == "A").DisplayName);
        Assert.Equal("Số căn cước * (12 ký tự số)", general.Headers.Single(header => header.ColumnLetter == "B").DisplayName);
        Assert.Equal("Quê quán / Tỉnh thành", general.Headers.Single(header => header.ColumnLetter == "R").DisplayName);
        Assert.Equal("Mã giới tính", general.Headers.Single(header => header.ColumnLetter == "H").DisplayName);
    }

    [OfficialWorkbookFact]
    public void ExtractsHeadersFromAlignedBusinessSheets()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);

        Assert.Equal(
            "Ngày đăng ký vào ngạch dự bị * (Định dạng dd/MM/yyyy)",
            inspection.Sheet("4.Thông tin đăng ký ngạch dự bị").Headers.Single(header => header.ColumnLetter == "C").DisplayName);
        Assert.Equal(
            "Địa phương đăng ký ngạch dự bị * / Tỉnh thành",
            inspection.Sheet("4.Thông tin đăng ký ngạch dự bị").Headers.Single(header => header.ColumnLetter == "H").DisplayName);
        Assert.Equal(
            "Tên đơn vị DBĐV *",
            inspection.Sheet("5.Thông tin sắp xếp đơn vị DBĐV").Headers.Single(header => header.ColumnLetter == "G").DisplayName);
    }

    [OfficialWorkbookFact]
    public void MarksRequiredAndHiddenColumns()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);
        var general = inspection.Sheet("1.Thông tin chung");

        Assert.True(general.Headers.Single(header => header.ColumnLetter == "B").IsRequired);
        Assert.True(general.Headers.Single(header => header.ColumnLetter == "H").IsHidden);
        Assert.False(general.Headers.Single(header => header.ColumnLetter == "J").IsRequired);
    }

    [OfficialWorkbookFact]
    public void CapturesListValidationFormulaFromFirstDataRow()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);

        Assert.Equal(
            "DuLieuThamChieu!$CP$3:$CP$4",
            inspection.Sheet("1.Thông tin chung").Headers.Single(header => header.ColumnLetter == "C").ValidationFormula);
        Assert.Equal(
            "DuLieuThamChieu!$BR$3:$BR$36",
            inspection.Sheet("4.Thông tin đăng ký ngạch dự bị").Headers.Single(header => header.ColumnLetter == "H").ValidationFormula);
        Assert.Null(inspection.Sheet("1.Thông tin chung").Headers.Single(header => header.ColumnLetter == "B").ValidationFormula);
    }

    [OfficialWorkbookFact]
    public void ResolvesValidationLookupValues()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);

        Assert.Equal(
            ["Hạng 1", "Hạng 2"],
            inspection.ValidationLookups["DuLieuThamChieu!$CP$3:$CP$4"].Values);
        Assert.Contains(
            "Thành phố Hồ Chí Minh",
            inspection.ValidationLookups["DuLieuThamChieu!$BR$3:$BR$36"].Values);
    }

    [OfficialWorkbookFact]
    public void ResolvesValidationLookupCodesFromAdjacentColumn()
    {
        var inspection = OfficialTemplateDetector.Inspect(WorkbookPath);

        Assert.Contains(
            new LookupItem("Hạng 1", "1"),
            inspection.ValidationLookups["DuLieuThamChieu!$CP$3:$CP$4"].Items);
        Assert.Contains(
            new LookupItem("An Giang", "91"),
            inspection.ValidationLookups["DuLieuThamChieu!$BR$3:$BR$36"].Items);
    }

    [OfficialWorkbookFact]
    public void CopiesOfficialTemplateWithoutChangingSource()
    {
        var beforeHash = Sha256(WorkbookPath);
        var destination = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");

        try
        {
            OfficialTemplateWorkbook.CopyTemplate(WorkbookPath, destination);

            Assert.True(File.Exists(destination));
            Assert.True(OfficialTemplateDetector.IsOfficialTemplate(destination));
            Assert.Equal(beforeHash, Sha256(WorkbookPath));
            Assert.Equal(beforeHash, Sha256(destination));
        }
        finally
        {
            File.Delete(destination);
        }
    }

    [OfficialWorkbookFact]
    public void CopyRefusesToOverwriteByDefault()
    {
        var destination = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        File.WriteAllText(destination, "existing");

        try
        {
            Assert.Throws<IOException>(() => OfficialTemplateWorkbook.CopyTemplate(WorkbookPath, destination));
        }
        finally
        {
            File.Delete(destination);
        }
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
