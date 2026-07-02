using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.App.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    private string workbookPath = "QNDB_đợt_2_final.xlsx";

    [ObservableProperty]
    private string databasePath = "data/qndb-showcase.db";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private string exportPath = "data/qndb-export.xlsx";

    [ObservableProperty]
    private string statusMessage = "Sẵn sàng nhập template chính thức.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    private bool isBusy;

    [ObservableProperty]
    private int personnelCount;

    [ObservableProperty]
    private int batchCount;

    [ObservableProperty]
    private int backupCount;

    [ObservableProperty]
    private int auditCount;

    [ObservableProperty]
    private string latestBatch = "Chưa có dữ liệu";

    [ObservableProperty]
    private string issueSummary = "Chưa có kết quả rà soát.";

    [ObservableProperty]
    private bool hasBackups;

    [ObservableProperty]
    private bool hasNoBackups = true;

    public ObservableCollection<BackupListItem> Backups { get; } = [];

    [RelayCommand(CanExecute = nameof(CanImport))]
    public async Task ImportAsync()
    {
        if (!File.Exists(WorkbookPath))
        {
            StatusMessage = "Không tìm thấy file Excel.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang nhập template chính thức...";

        try
        {
            await using var dbContext = CreateDbContext();
            await dbContext.Database.EnsureCreatedAsync();

            var backupDirectory = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!, "backups");
            await new OfficialTemplateImportPipeline(dbContext, backupDirectory).RunAsync(WorkbookPath);
            await RefreshAsync();
            StatusMessage = "Nhập template chính thức hoàn tất.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không nhập được dữ liệu: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    public async Task ExportAsync()
    {
        if (!File.Exists(WorkbookPath))
        {
            StatusMessage = "Không tìm thấy file template để xuất.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang xuất template chính thức...";

        try
        {
            await using var dbContext = CreateDbContext();
            await dbContext.Database.EnsureCreatedAsync();
            var count = await new OfficialTemplateExporter(dbContext)
                .ExportAsync(WorkbookPath, ExportPath, overwrite: true);
            StatusMessage = $"Đã xuất {count} hồ sơ vào template chính thức.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không xuất được template: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    public async Task RefreshAsync()
    {
        IsBusy = true;

        try
        {
            await using var dbContext = CreateDbContext();
            await dbContext.Database.EnsureCreatedAsync();

            PersonnelCount = await dbContext.QuanNhan.CountAsync();
            BatchCount = await dbContext.ImportBatches.CountAsync();
            BackupCount = await dbContext.ImportBackups.CountAsync();
            AuditCount = await dbContext.AuditLogs.CountAsync();

            var latest = (await dbContext.ImportBatches.ToListAsync())
                .OrderByDescending(batch => batch.StartedAt)
                .FirstOrDefault();
            LatestBatch = latest is null
                ? "Chưa có dữ liệu"
                : $"{latest.Status}: tạo {latest.SuccessRows}, bỏ qua {latest.SkippedRows}, lỗi {latest.ErrorRows}";
            IssueSummary = latest is null
                ? "Chưa có kết quả rà soát."
                : await BuildIssueSummaryAsync(dbContext, latest.Id);

            Backups.Clear();
            foreach (var backup in await new BackupHistoryQuery(dbContext).ListNewestFirstAsync(limit: 8))
            {
                Backups.Add(new BackupListItem(
                    backup.BackupType,
                    backup.BackupFileName,
                    backup.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm")));
            }
            HasBackups = Backups.Count > 0;
            HasNoBackups = !HasBackups;

            StatusMessage = "Đã cập nhật tổng quan.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không đọc được database: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanImport()
    {
        return !IsBusy && !string.IsNullOrWhiteSpace(WorkbookPath) && !string.IsNullOrWhiteSpace(DatabasePath);
    }

    private bool CanRefresh()
    {
        return !IsBusy && !string.IsNullOrWhiteSpace(DatabasePath);
    }

    private bool CanExport()
    {
        return !IsBusy &&
               !string.IsNullOrWhiteSpace(WorkbookPath) &&
               !string.IsNullOrWhiteSpace(DatabasePath) &&
               !string.IsNullOrWhiteSpace(ExportPath);
    }

    private static async Task<string> BuildIssueSummaryAsync(ReserveForceDbContext dbContext, string importBatchId)
    {
        var issues = await dbContext.DataQualityIssues
            .Where(issue => issue.ImportBatchId == importBatchId)
            .ToListAsync();
        if (issues.Count == 0)
        {
            return "Không có lỗi hoặc cảnh báo.";
        }

        return string.Join(" | ", issues
            .GroupBy(issue => issue.IssueCode)
            .OrderBy(group => group.Key)
            .Select(group => $"{Label(group.Key)}: {group.Count()}"));
    }

    private static string Label(string issueCode)
    {
        return issueCode switch
        {
            "DUPLICATE_CCCD" => "Trùng CCCD",
            "INVALID_CCCD" => "CCCD sai định dạng",
            "MISSING_CCCD" => "Thiếu CCCD",
            "MISSING_FULL_NAME" => "Thiếu họ tên",
            _ => issueCode
        };
    }

    private ReserveForceDbContext CreateDbContext()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!);
        var options = new DbContextOptionsBuilder<ReserveForceDbContext>()
            .UseSqlite($"Data Source={DatabasePath}")
            .Options;
        return new ReserveForceDbContext(options);
    }
}

public sealed record BackupListItem(string Type, string FileName, string CreatedAt);
