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
    [NotifyCanExecuteChangedFor(nameof(CreateManualBackupCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreSelectedBackupCommand))]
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
    private string latestRestore = "Chưa có lần phục hồi nào.";

    [ObservableProperty]
    private bool hasBackups;

    [ObservableProperty]
    private bool hasNoBackups = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RestoreSelectedBackupCommand))]
    private BackupListItem? selectedBackup;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RestoreSelectedBackupCommand))]
    private bool restoreConfirmed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RestoreSelectedBackupCommand))]
    private bool selectedBackupCanRestore;

    [ObservableProperty]
    private string restorePreflightStatus = "Chọn một backup để kiểm tra restore.";

    [ObservableProperty]
    private PersonnelPreviewItem? selectedPerson;

    [ObservableProperty]
    private string personnelSearch = string.Empty;

    [ObservableProperty]
    private bool hasNoPeople = true;

    [ObservableProperty]
    private string peopleEmptyMessage = "Không có hồ sơ phù hợp.";

    public ObservableCollection<BackupListItem> Backups { get; } = [];
    public ObservableCollection<PersonnelPreviewItem> People { get; } = [];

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

    [RelayCommand(CanExecute = nameof(CanCreateManualBackup))]
    public async Task CreateManualBackupAsync()
    {
        IsBusy = true;
        StatusMessage = "Đang tạo backup thủ công...";

        try
        {
            await using var dbContext = CreateDbContext();
            await dbContext.Database.EnsureCreatedAsync();
            var backup = await new ManualBackupService(dbContext, BackupDirectory()).CreateAsync();
            await RefreshAsync();
            StatusMessage = $"Đã tạo backup thủ công: {backup.BackupFileName}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không tạo được backup: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRestoreSelectedBackup))]
    public async Task RestoreSelectedBackupAsync()
    {
        if (SelectedBackup is null)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang phục hồi từ backup...";

        try
        {
            await using var dbContext = CreateDbContext();
            await dbContext.Database.EnsureCreatedAsync();
            var result = await new BackupRestoreService(dbContext, BackupDirectory()).RestoreAsync(SelectedBackup.Id);
            RestoreConfirmed = false;
            await RefreshAsync();
            StatusMessage = result.Restored
                ? "Đã phục hồi database từ backup."
                : $"Không thể phục hồi: {LabelBackupStatus(result.Status)}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không phục hồi được backup: {ex.Message}";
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
            LatestRestore = await BuildLatestRestoreAsync(dbContext);

            await RefreshPeopleAsync(dbContext, PersonnelSearch);

            Backups.Clear();
            var verifier = new BackupIntegrityVerifier(dbContext);
            foreach (var backup in await new BackupHistoryQuery(dbContext).ListNewestFirstAsync(limit: 8))
            {
                var integrity = await verifier.CheckAsync(backup.Id);
                Backups.Add(new BackupListItem(
                    backup.Id,
                    backup.BackupType,
                    backup.BackupFileName,
                    backup.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                    LabelBackupStatus(integrity.Status)));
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

    partial void OnSelectedBackupChanged(BackupListItem? value)
    {
        RestoreConfirmed = false;
        _ = CheckSelectedBackupPreflightAsync(value);
    }

    partial void OnPersonnelSearchChanged(string value)
    {
        _ = RefreshPeopleForSearchAsync();
    }

    private async Task RefreshPeopleForSearchAsync()
    {
        var searchTerm = PersonnelSearch;
        try
        {
            await using var dbContext = CreateDbContext();
            await dbContext.Database.EnsureCreatedAsync();
            await RefreshPeopleAsync(dbContext, searchTerm);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không tìm được quân nhân: {ex.Message}";
        }
    }

    private async Task RefreshPeopleAsync(ReserveForceDbContext dbContext, string searchTerm)
    {
        var people = await new PersonnelListQuery(dbContext).ListFirstAsync(searchTerm: searchTerm);
        if (PersonnelSearch != searchTerm)
        {
            return;
        }

        People.Clear();
        foreach (var person in people)
        {
            People.Add(new PersonnelPreviewItem(person.FullName, person.MaskedCitizenId, person.CreatedAt));
        }
        HasNoPeople = People.Count == 0;

        if (SelectedPerson is not null && !People.Contains(SelectedPerson))
        {
            SelectedPerson = null;
        }
    }

    private async Task CheckSelectedBackupPreflightAsync(BackupListItem? backup)
    {
        SelectedBackupCanRestore = false;
        RestorePreflightStatus = backup is null
            ? "Chọn một backup để kiểm tra restore."
            : "Đang kiểm tra backup...";

        if (backup is null)
        {
            return;
        }

        try
        {
            await using var dbContext = CreateDbContext();
            await dbContext.Database.EnsureCreatedAsync();
            var result = await new BackupRestorePreflight(dbContext).CheckAsync(backup.Id);
            if (SelectedBackup?.Id != backup.Id)
            {
                return;
            }

            SelectedBackupCanRestore = result.CanRestore;
            RestorePreflightStatus = result.CanRestore
                ? "Backup đạt kiểm tra restore."
                : $"Không thể restore: {LabelBackupStatus(result.Status)}.";
        }
        catch (Exception ex)
        {
            RestorePreflightStatus = $"Không kiểm tra được backup: {ex.Message}";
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

    private bool CanCreateManualBackup()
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

    private bool CanRestoreSelectedBackup()
    {
        return !IsBusy && SelectedBackup is not null && SelectedBackupCanRestore && RestoreConfirmed;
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

    private static async Task<string> BuildLatestRestoreAsync(ReserveForceDbContext dbContext)
    {
        var restore = (await dbContext.AuditLogs
            .Where(item => item.Action == "RESTORE_COMPLETED")
            .ToListAsync())
            .OrderByDescending(item => item.CreatedAt)
            .FirstOrDefault();

        return restore is null
            ? "Chưa có lần phục hồi nào."
            : $"{restore.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}: {restore.Summary}";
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

    private static string LabelBackupStatus(string status)
    {
        return status switch
        {
            "OK" => "Toàn vẹn",
            "MISSING_FILE" => "Thiếu file",
            "HASH_MISMATCH" => "Sai mã kiểm tra",
            "INVALID_SQLITE" => "Không phải SQLite hợp lệ",
            "RESTORED" => "Đã phục hồi",
            _ => status
        };
    }

    private string BackupDirectory()
    {
        return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!, "backups");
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

public sealed record BackupListItem(string Id, string Type, string FileName, string CreatedAt, string IntegrityStatus);
public sealed record PersonnelPreviewItem(string FullName, string MaskedCitizenId, string CreatedAt);
