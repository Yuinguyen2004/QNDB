using ReserveForce.App.ViewModels;
using ReserveForce.Data;

namespace ReserveForce.Tests;

public sealed class MainWindowViewModelTests
{
    [Fact]
    public async Task RefreshReadsAggregateStatusWithoutPersonnelDetails()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "TEST PERSON",
            FullNameNormalized = "TEST PERSON"
        });
        var batch = new ImportBatch
        {
            SourceType = "OFFICIAL_TEMPLATE",
            Status = "IMPORTED",
            SuccessRows = 1,
            ErrorRows = 2
        };
        database.Context.ImportBatches.Add(batch);
        database.Context.ImportBackups.Add(new ImportBackup
        {
            BackupFileName = "before-import-test.rfbackup",
            BackupPath = database.Path,
            BackupFileHash = "hash",
            BackupType = "BEFORE_IMPORT"
        });
        database.Context.AuditLogs.Add(new AuditLog
        {
            Action = "IMPORT_COMMITTED",
            EntityType = "import_batch"
        });
        await database.Context.SaveChangesAsync();

        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

        await viewModel.RefreshAsync();

        Assert.Equal(1, viewModel.PersonnelCount);
        Assert.Equal(1, viewModel.BatchCount);
        Assert.Equal(1, viewModel.BackupCount);
        Assert.Equal(1, viewModel.AuditCount);
        Assert.Equal("Đã cập nhật tổng quan.", viewModel.StatusMessage);
        Assert.Contains("IMPORTED", viewModel.LatestBatch);
        Assert.Equal("Không có lỗi hoặc cảnh báo.", viewModel.IssueSummary);
        Assert.DoesNotContain("TEST PERSON", viewModel.LatestBatch);
        Assert.Single(viewModel.Backups);
        Assert.True(viewModel.HasBackups);
        Assert.False(viewModel.HasNoBackups);
    }

    [Fact]
    public async Task RefreshShowsAggregateIssueSummary()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var batch = new ImportBatch
        {
            SourceType = "OFFICIAL_TEMPLATE",
            Status = "IMPORTED"
        };
        database.Context.ImportBatches.Add(batch);
        database.Context.DataQualityIssues.Add(new DataQualityIssue
        {
            ImportBatchId = batch.Id,
            Severity = "WARNING",
            IssueCode = "MISSING_CCCD",
            Message = "Thiếu CCCD."
        });
        database.Context.DataQualityIssues.Add(new DataQualityIssue
        {
            ImportBatchId = batch.Id,
            Severity = "ERROR",
            IssueCode = "INVALID_CCCD",
            Message = "CCCD không đúng 12 chữ số."
        });
        await database.Context.SaveChangesAsync();

        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

        await viewModel.RefreshAsync();

        Assert.Contains("Thiếu CCCD: 1", viewModel.IssueSummary);
        Assert.Contains("CCCD sai định dạng: 1", viewModel.IssueSummary);
    }
}
