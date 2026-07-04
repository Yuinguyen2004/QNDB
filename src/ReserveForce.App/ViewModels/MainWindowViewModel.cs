using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;
using ReserveForce.Template;

namespace ReserveForce.App.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    private readonly string recentDatabasePathFile;
    private readonly IOcrDocumentAnalyzer ocrAnalyzer;
    private OcrSidecarResponse? latestOcrResponse;
    private string draftRowsSourceType = string.Empty;

    public MainWindowViewModel()
        : this(DefaultRecentDatabasePathFile())
    {
    }

    public MainWindowViewModel(string recentDatabasePathFile)
        : this(recentDatabasePathFile, new OcrSidecarProcessAnalyzer())
    {
    }

    public MainWindowViewModel(string recentDatabasePathFile, IOcrDocumentAnalyzer ocrAnalyzer)
    {
        this.recentDatabasePathFile = recentDatabasePathFile;
        this.ocrAnalyzer = ocrAnalyzer;
        var savedPath = ReadRecentDatabasePath(recentDatabasePathFile);
        if (!string.IsNullOrWhiteSpace(savedPath))
        {
            databasePath = savedPath;
        }
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReviewImportCommand))]
    private string workbookPath = "QNDB_đợt_2_final.xlsx";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnalyzeLegacyExcelCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadLegacyRowsCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageLegacyExcelCommand))]
    private string legacyWorkbookPath = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunOcrCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageOcrCommand))]
    private string ocrFilePath = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReviewImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateManualBackupCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreSelectedBackupCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestReviewedBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestTemplateBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestLegacyBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestOcrBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(SavePersonCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedPersonCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestorePersonByIdCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageLegacyExcelCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageOcrCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResolveLegacySoftDuplicatesAsCreateNewCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResolveLegacySoftDuplicatesAsSkipCommand))]
    private string databasePath = "data/qndb-showcase.db";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReviewImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateManualBackupCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreSelectedBackupCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestReviewedBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestTemplateBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestLegacyBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestOcrBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(SavePersonCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedPersonCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestorePersonByIdCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageLegacyExcelCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageOcrCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResolveLegacySoftDuplicatesAsCreateNewCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResolveLegacySoftDuplicatesAsSkipCommand))]
    private string databasePassphrase = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private string exportPath = "data/qndb-export.xlsx";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadManualTemplateFieldsCommand))]
    private string exportTemplatePath = "QNDB_đợt_2_final.xlsx";

    [ObservableProperty]
    private string statusMessage = "Sẵn sàng. Mở tệp dữ liệu, tra cứu hồ sơ hoặc nhập dữ liệu mới.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReviewImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateManualBackupCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreSelectedBackupCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestReviewedBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestTemplateBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(CommitLatestLegacyBatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(SavePersonCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedPersonCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestorePersonByIdCommand))]
    [NotifyCanExecuteChangedFor(nameof(AnalyzeLegacyExcelCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadLegacyRowsCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageLegacyExcelCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunOcrCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageOcrCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResolveLegacySoftDuplicatesAsCreateNewCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResolveLegacySoftDuplicatesAsSkipCommand))]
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
    private string restorePreflightStatus = "Chọn một bản sao lưu để kiểm tra trước khi phục hồi.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SavePersonCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedPersonCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearSelectedPersonCommand))]
    private PersonnelPreviewItem? selectedPerson;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SavePersonCommand))]
    private string personName = string.Empty;

    [ObservableProperty]
    private string personCitizenId = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RestorePersonByIdCommand))]
    private string restorePersonId = string.Empty;

    [ObservableProperty]
    private string personnelSearch = string.Empty;

    [ObservableProperty]
    private bool hasNoPeople = true;

    [ObservableProperty]
    private string peopleEmptyMessage = "Không có hồ sơ phù hợp.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StageLegacyExcelCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageOcrCommand))]
    private bool importWarningsReviewed;

    [ObservableProperty]
    private string ocrSourceText = string.Empty;

    [ObservableProperty]
    private string selectedCitizenIdFilter = AllCitizenIdFilter;

    [ObservableProperty]
    private string legacySelectedSheet = string.Empty;

    [ObservableProperty]
    private int legacyHeaderRow;

    [ObservableProperty]
    private LegacyColumnOption? legacySttColumn;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadLegacyRowsCommand))]
    [NotifyCanExecuteChangedFor(nameof(StageLegacyExcelCommand))]
    private LegacyColumnOption? legacyFullNameColumn;

    [ObservableProperty]
    private LegacyColumnOption? legacyCitizenIdColumn;

    [ObservableProperty]
    private LegacyColumnOption? legacyBirthColumn;

    [ObservableProperty]
    private LegacyColumnOption? legacyCurrentAddressColumn;

    [ObservableProperty]
    private LegacyColumnOption? legacyPhoneColumn;

    [ObservableProperty]
    private LegacyColumnOption? legacyRankColumn;

    [ObservableProperty]
    private LegacyColumnOption? legacyTitleColumn;

    [ObservableProperty]
    private LegacyColumnOption? legacyFormerUnitColumn;

    public ObservableCollection<BackupListItem> Backups { get; } = [];
    public ObservableCollection<PersonnelPreviewItem> People { get; } = [];
    public ObservableCollection<ManualTemplateFieldItem> ManualTemplateFields { get; } = [];
    public ObservableCollection<string> CitizenIdFilters { get; } = [AllCitizenIdFilter, MissingCitizenIdFilter, PresentCitizenIdFilter];
    public ObservableCollection<string> LegacySheets { get; } = [];
    public ObservableCollection<LegacyColumnOption> LegacyColumns { get; } = [];
    public ObservableCollection<LegacyDraftRowItem> LegacyRows { get; } = [];

    [RelayCommand]
    private void UseNewDatabase()
    {
        DatabasePath = Path.Combine("data", $"qndb-showcase-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.db");
        StatusMessage = "Đã chọn tệp dữ liệu mới. Nhập mật khẩu dữ liệu rồi rà soát hoặc nhập dữ liệu.";
        PersonnelCount = 0;
        BatchCount = 0;
        BackupCount = 0;
        AuditCount = 0;
        LatestBatch = "Chưa có dữ liệu";
        IssueSummary = "Chưa có kết quả rà soát.";
        LatestRestore = "Chưa có lần phục hồi nào.";
        Backups.Clear();
        People.Clear();
        HasNoBackups = true;
        HasBackups = false;
        HasNoPeople = true;
        PeopleEmptyMessage = "Không có hồ sơ phù hợp.";
    }

    partial void OnDatabasePathChanged(string value)
    {
        SaveRecentDatabasePath(value);
    }

    [RelayCommand(CanExecute = nameof(CanImport))]
    public async Task ImportAsync()
    {
        if (!File.Exists(WorkbookPath))
        {
            StatusMessage = "Không tìm thấy file Excel.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang nhập mẫu chính thức...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);

            var backupDirectory = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!, "backups");
            await new OfficialTemplateImportPipeline(dbContext, backupDirectory).RunAsync(WorkbookPath);
            await RefreshAsync();
            StatusMessage = "Đã nhập mẫu chính thức.";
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

    [RelayCommand(CanExecute = nameof(CanReviewImport))]
    public async Task ReviewImportAsync()
    {
        if (!File.Exists(WorkbookPath))
        {
            StatusMessage = "Không tìm thấy file Excel.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang rà soát mẫu chính thức...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            await new OfficialTemplateImportPipeline(dbContext, BackupDirectory()).StageForReviewAsync(WorkbookPath);
            await RefreshAsync();
            StatusMessage = "Đã rà soát mẫu chính thức. Dữ liệu đang chờ lưu.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không rà soát được dữ liệu: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAnalyzeLegacyExcel))]
    public Task AnalyzeLegacyExcelAsync()
    {
        try
        {
            if (!File.Exists(LegacyWorkbookPath))
            {
                StatusMessage = "Không tìm thấy file Excel khác mẫu.";
                return Task.CompletedTask;
            }

            using var dbContext = CreateDbContext();
            var service = new LegacyExcelIntakeService(dbContext);
            var analysis = service.Analyze(LegacyWorkbookPath, string.IsNullOrWhiteSpace(LegacySelectedSheet) ? null : LegacySelectedSheet);
            ApplyLegacyAnalysis(analysis);
            StatusMessage = $"Đã nhận diện trang tính {analysis.SelectedSheet}, dòng tiêu đề {analysis.HeaderRow}. Kiểm tra cột trước khi nạp dòng.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không nhận diện được Excel khác mẫu: {ex.Message}";
        }

        return Task.CompletedTask;
    }

    [RelayCommand(CanExecute = nameof(CanLoadLegacyRows))]
    public Task LoadLegacyRowsAsync()
    {
        try
        {
            using var dbContext = CreateDbContext();
            var service = new LegacyExcelIntakeService(dbContext);
            var rows = service.ReadRows(LegacyWorkbookPath, BuildLegacyMapping());
            LegacyRows.Clear();
            foreach (var row in rows)
            {
                LegacyRows.Add(new LegacyDraftRowItem(row));
            }

            draftRowsSourceType = "LEGACY_EXCEL";
            StatusMessage = $"Đã nạp {LegacyRows.Count} dòng nháp từ Excel khác mẫu. Có thể sửa trước khi đưa vào rà soát.";
            StageLegacyExcelCommand.NotifyCanExecuteChanged();
            StageOcrCommand.NotifyCanExecuteChanged();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không nạp được dòng nháp: {ex.Message}";
        }

        return Task.CompletedTask;
    }

    [RelayCommand(CanExecute = nameof(CanStageLegacyExcel))]
    public async Task StageLegacyExcelAsync()
    {
        IsBusy = true;
        StatusMessage = "Đang đưa Excel khác mẫu vào danh sách rà soát...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var batch = await new LegacyExcelIntakeService(dbContext).StageAsync(
                LegacyWorkbookPath,
                LegacySelectedSheet,
                LegacyRows.Select(row => row.ToDraftRow()));
            ImportWarningsReviewed = false;
            await RefreshAsync();
            StatusMessage = $"Đã đưa Excel khác mẫu vào lô rà soát: {batch.TotalRows} dòng, {batch.WarningRows} cảnh báo, {batch.ConflictRows} nghi trùng.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không đưa được Excel khác mẫu vào rà soát: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRunOcr))]
    public async Task RunOcrAsync()
    {
        if (!File.Exists(OcrFilePath))
        {
            ClearOcrDraftRows();
            StatusMessage = "Không tìm thấy file scan/PDF/ảnh.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang đọc file scan/PDF/ảnh...";

        try
        {
            var response = await ocrAnalyzer.AnalyzeAsync(new OcrSidecarRequest(OcrFilePath));
            if (!response.IsOk)
            {
                ClearOcrDraftRows();
                OcrSourceText = string.Join("; ", response.Errors);
                StatusMessage = $"Không đọc được file: {response.ErrorMessage}";
                StageOcrCommand.NotifyCanExecuteChanged();
                return;
            }

            if (response.DraftRows.Count > 200)
            {
                ClearOcrDraftRows();
                OcrSourceText = "Kết quả đọc file vượt giới hạn 200 dòng.";
                StatusMessage = "Kết quả đọc file vượt giới hạn 200 dòng. Hãy tách file nhỏ hơn.";
                StageOcrCommand.NotifyCanExecuteChanged();
                return;
            }

            latestOcrResponse = response;
            LegacyRows.Clear();
            foreach (var row in OcrIntakeService.ToDraftRows(response))
            {
                LegacyRows.Add(new LegacyDraftRowItem(row));
            }

            draftRowsSourceType = "OCR";
            ImportWarningsReviewed = false;
            OcrSourceText = string.Join(
                Environment.NewLine + Environment.NewLine,
                response.Pages.Select(page => $"Trang {page.PageNumber}: {page.PlainText}").Where(text => !string.IsNullOrWhiteSpace(text)));
            StatusMessage = $"Đã đọc {LegacyRows.Count} dòng nháp. Kiểm tra/sửa trước khi đưa vào rà soát.";
            StageOcrCommand.NotifyCanExecuteChanged();
            StageLegacyExcelCommand.NotifyCanExecuteChanged();
        }
        catch (Exception ex)
        {
            ClearOcrDraftRows();
            OcrSourceText = ex.Message;
            StatusMessage = $"Không đọc được file: {ex.Message}";
            StageOcrCommand.NotifyCanExecuteChanged();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanStageOcr))]
    public async Task StageOcrAsync()
    {
        if (latestOcrResponse is null)
        {
            StatusMessage = "Chưa có kết quả đọc file để đưa vào rà soát.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang đưa kết quả đọc file vào danh sách rà soát...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var batch = await new OcrIntakeService(dbContext, ocrAnalyzer).StageAsync(
                OcrFilePath,
                latestOcrResponse,
                LegacyRows.Select(row => row.ToDraftRow()));
            ImportWarningsReviewed = false;
            await RefreshAsync();
            StatusMessage = $"Đã đưa kết quả đọc file vào lô rà soát: {batch.TotalRows} dòng, {batch.WarningRows} cảnh báo, {batch.ConflictRows} nghi trùng.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không đưa được kết quả đọc file vào rà soát: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanResolveLegacySoftDuplicates))]
    public async Task ResolveLegacySoftDuplicatesAsCreateNewAsync()
    {
        await ResolveLegacySoftDuplicatesAsync("CREATE_NEW", "Đã chọn tạo mới các dòng nghi trùng.");
    }

    [RelayCommand(CanExecute = nameof(CanResolveLegacySoftDuplicates))]
    public async Task ResolveLegacySoftDuplicatesAsSkipAsync()
    {
        await ResolveLegacySoftDuplicatesAsync("SKIP_IMPORT_ROW", "Đã chọn bỏ qua các dòng nghi trùng.");
    }

    [RelayCommand(CanExecute = nameof(CanCommitLatestReviewedBatch))]
    public async Task CommitLatestReviewedBatchAsync()
    {
        await CommitLatestReviewedBatchAsync(null, "dữ liệu nhập");
    }

    [RelayCommand(CanExecute = nameof(CanCommitLatestReviewedBatch))]
    public async Task CommitLatestTemplateBatchAsync()
    {
        await CommitLatestReviewedBatchAsync("OFFICIAL_TEMPLATE", "mẫu chính thức");
    }

    [RelayCommand(CanExecute = nameof(CanCommitLatestReviewedBatch))]
    public async Task CommitLatestLegacyBatchAsync()
    {
        await CommitLatestReviewedBatchAsync("LEGACY_EXCEL", "Excel khác mẫu");
    }

    [RelayCommand(CanExecute = nameof(CanCommitLatestReviewedBatch))]
    public async Task CommitLatestOcrBatchAsync()
    {
        await CommitLatestReviewedBatchAsync("OCR", "dữ liệu scan/PDF/ảnh");
    }

    private async Task CommitLatestReviewedBatchAsync(string? sourceType, string label)
    {
        IsBusy = true;
        StatusMessage = $"Đang lưu lô {label}...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var batch = (await dbContext.ImportBatches.ToListAsync())
                .Where(item => item.Status == "PENDING")
                .Where(item => sourceType is null || item.SourceType == sourceType)
                .OrderByDescending(item => item.StartedAt)
                .FirstOrDefault();
            if (batch is null)
            {
                StatusMessage = $"Không có lô {label} đang chờ lưu.";
                return;
            }

            if ((batch.SourceType == "LEGACY_EXCEL" || batch.SourceType == "OCR") &&
                batch.WarningRows > 0 &&
                !ImportWarningsReviewed)
            {
                StatusMessage = $"{label} còn cảnh báo. Đánh dấu đã xem cảnh báo trước khi lưu.";
                return;
            }

            await new OfficialTemplateImportPipeline(dbContext, BackupDirectory()).CommitReviewedAsync(batch.Id);
            ImportWarningsReviewed = false;
            await RefreshAsync();
            StatusMessage = $"Đã lưu lô {label}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không lưu được lô {label}: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    public async Task ExportAsync()
    {
        if (!File.Exists(ExportTemplatePath))
        {
            StatusMessage = "Không tìm thấy file mẫu để xuất.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang xuất theo mẫu chính thức...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var missingCitizenIdCount = await dbContext.QuanNhan
                .CountAsync(person => person.DeletedAt == null && person.CitizenIdNormalized == null);
            var count = await new OfficialTemplateExporter(dbContext)
                .ExportAsync(ExportTemplatePath, ExportPath, overwrite: true);
            StatusMessage = missingCitizenIdCount == 0
                ? $"Đã xuất {count} hồ sơ vào mẫu chính thức."
                : $"Đã xuất {count} hồ sơ. Cảnh báo: {missingCitizenIdCount} hồ sơ thiếu CCCD được xuất trống.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không xuất được mẫu: {ex.Message}";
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
        StatusMessage = "Đang tạo bản sao lưu thủ công...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var backup = await new ManualBackupService(dbContext, BackupDirectory()).CreateAsync();
            await RefreshAsync();
            StatusMessage = $"Đã tạo bản sao lưu thủ công: {backup.BackupFileName}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không tạo được bản sao lưu: {ex.Message}";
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
        StatusMessage = "Đang phục hồi từ bản sao lưu...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var result = await new BackupRestoreService(dbContext, BackupDirectory()).RestoreAsync(SelectedBackup.Id);
            RestoreConfirmed = false;
            await RefreshAsync();
            StatusMessage = result.Restored
                ? "Đã phục hồi tệp dữ liệu từ bản sao lưu."
                : $"Không thể phục hồi: {LabelBackupStatus(result.Status)}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không phục hồi được bản sao lưu: {ex.Message}";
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
            await EnsureDatabaseReadyAsync(dbContext);

            PersonnelCount = await dbContext.QuanNhan.CountAsync();
            BatchCount = await dbContext.ImportBatches.CountAsync();
            BackupCount = await dbContext.ImportBackups.CountAsync();
            AuditCount = await dbContext.AuditLogs.CountAsync();

            var latest = (await dbContext.ImportBatches.ToListAsync())
                .OrderByDescending(batch => batch.StartedAt)
                .FirstOrDefault();
            LatestBatch = latest is null
                ? "Chưa có dữ liệu"
                : $"{LabelImportSource(latest.SourceType)} | {LabelBatchStatus(latest.Status)}: tạo {latest.SuccessRows}, bỏ qua {latest.SkippedRows}, lỗi {latest.ErrorRows}";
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
            StatusMessage = $"Không đọc được tệp dữ liệu: {ex.Message}";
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

    partial void OnSelectedPersonChanged(PersonnelPreviewItem? value)
    {
        PersonName = value?.FullName ?? string.Empty;
        PersonCitizenId = string.Empty;
        RestorePersonId = value?.Id ?? string.Empty;
        LoadManualTemplateFieldsFromRawJson(value?.SourceRawJson);
        SavePersonCommand.NotifyCanExecuteChanged();
        DeleteSelectedPersonCommand.NotifyCanExecuteChanged();
        ClearSelectedPersonCommand.NotifyCanExecuteChanged();
    }

    partial void OnPersonnelSearchChanged(string value)
    {
        _ = RefreshPeopleForSearchAsync();
    }

    partial void OnSelectedCitizenIdFilterChanged(string value)
    {
        _ = RefreshPeopleForSearchAsync();
    }

    partial void OnOcrFilePathChanged(string value)
    {
        if (draftRowsSourceType == "OCR")
        {
            LegacyRows.Clear();
            draftRowsSourceType = string.Empty;
            latestOcrResponse = null;
            OcrSourceText = string.Empty;
        }

        StageOcrCommand.NotifyCanExecuteChanged();
        StageLegacyExcelCommand.NotifyCanExecuteChanged();
    }

    private async Task RefreshPeopleForSearchAsync()
    {
        var searchTerm = PersonnelSearch;
        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            await RefreshPeopleAsync(dbContext, searchTerm);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không tìm được quân nhân: {ex.Message}";
        }
    }

    private async Task RefreshPeopleAsync(ReserveForceDbContext dbContext, string searchTerm)
    {
        var people = await new PersonnelListQuery(dbContext).ListFirstAsync(
            searchTerm: searchTerm,
            missingCitizenIdOnly: SelectedCitizenIdFilter == MissingCitizenIdFilter,
            citizenIdOnly: SelectedCitizenIdFilter == PresentCitizenIdFilter);
        if (PersonnelSearch != searchTerm)
        {
            return;
        }

        People.Clear();
        foreach (var person in people)
        {
            People.Add(new PersonnelPreviewItem(
                person.Id,
                person.FullName,
                person.MaskedCitizenId,
                person.CreatedAt,
                person.SourceRawJson,
                BuildTemplateFields(person.SourceRawJson)));
        }
        HasNoPeople = People.Count == 0;

        if (SelectedPerson is not null && !People.Contains(SelectedPerson))
        {
            SelectedPerson = null;
        }
    }

    [RelayCommand(CanExecute = nameof(CanSavePerson))]
    public async Task SavePersonAsync()
    {
        IsBusy = true;
        StatusMessage = SelectedPerson is null ? "Đang tạo hồ sơ..." : "Đang cập nhật hồ sơ...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var service = new PersonnelCrudService(dbContext);
            var sourceRawJson = BuildManualSourceRawJson();
            if (SelectedPerson is null)
            {
                await service.CreateAsync(PersonName, PersonCitizenId, sourceRawJson);
            }
            else
            {
                await service.UpdateAsync(SelectedPerson.Id, PersonName, PersonCitizenId, sourceRawJson);
            }

            await RefreshAsync();
            StatusMessage = "Đã lưu hồ sơ.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không lưu được hồ sơ: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanLoadManualTemplateFields))]
    public Task LoadManualTemplateFieldsAsync()
    {
        try
        {
            if (!File.Exists(ExportTemplatePath))
            {
                StatusMessage = "Không tìm thấy mẫu chính thức để nạp cột.";
                return Task.CompletedTask;
            }

            var inspection = OfficialTemplateDetector.Inspect(ExportTemplatePath);
            ManualTemplateFields.Clear();
            foreach (var header in inspection.Sheet("1.Thông tin chung").Headers
                         .Where(header => !header.IsHidden && !IsCoreManualColumn(header.ColumnNumber)))
            {
                ManualTemplateFields.Add(new ManualTemplateFieldItem(
                    header.ColumnNumber,
                    header.ColumnLetter,
                    header.DisplayName,
                    header.IsRequired,
                    string.Empty));
            }

            StatusMessage = $"Đã nạp {ManualTemplateFields.Count} trường từ mẫu.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không nạp được cột mẫu: {ex.Message}";
        }

        return Task.CompletedTask;
    }

    [RelayCommand(CanExecute = nameof(CanDeleteSelectedPerson))]
    public async Task DeleteSelectedPersonAsync()
    {
        if (SelectedPerson is null)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "Đang ẩn hồ sơ...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            await new PersonnelCrudService(dbContext).SoftDeleteAsync(SelectedPerson.Id);
            await RefreshAsync();
            StatusMessage = "Đã ẩn hồ sơ.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không ẩn được hồ sơ: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRestorePersonById))]
    public async Task RestorePersonByIdAsync()
    {
        IsBusy = true;
        StatusMessage = "Đang khôi phục hồ sơ...";

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            await new PersonnelCrudService(dbContext).RestoreAsync(RestorePersonId);
            await RefreshAsync();
            StatusMessage = "Đã khôi phục hồ sơ.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không khôi phục được hồ sơ: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanClearSelectedPerson))]
    public void ClearSelectedPerson()
    {
        SelectedPerson = null;
    }

    private async Task CheckSelectedBackupPreflightAsync(BackupListItem? backup)
    {
        SelectedBackupCanRestore = false;
        RestorePreflightStatus = backup is null
            ? "Chọn một bản sao lưu để kiểm tra trước khi phục hồi."
            : "Đang kiểm tra bản sao lưu...";

        if (backup is null)
        {
            return;
        }

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var result = await new BackupRestorePreflight(dbContext).CheckAsync(backup.Id);
            if (SelectedBackup?.Id != backup.Id)
            {
                return;
            }

            SelectedBackupCanRestore = result.CanRestore;
            RestorePreflightStatus = result.CanRestore
                ? "Bản sao lưu đạt kiểm tra phục hồi."
                : $"Không thể phục hồi: {LabelBackupStatus(result.Status)}.";
        }
        catch (Exception ex)
        {
            RestorePreflightStatus = $"Không kiểm tra được bản sao lưu: {ex.Message}";
        }
    }

    private bool CanImport()
    {
        return CanUseDatabase() && !string.IsNullOrWhiteSpace(WorkbookPath);
    }

    private bool CanLoadManualTemplateFields()
    {
        return !string.IsNullOrWhiteSpace(ExportTemplatePath);
    }

    private bool CanReviewImport()
    {
        return CanImport();
    }

    private bool CanAnalyzeLegacyExcel()
    {
        return !IsBusy && !string.IsNullOrWhiteSpace(LegacyWorkbookPath);
    }

    private bool CanLoadLegacyRows()
    {
        return !IsBusy &&
               File.Exists(LegacyWorkbookPath) &&
               !string.IsNullOrWhiteSpace(LegacySelectedSheet) &&
               LegacyHeaderRow > 0 &&
               LegacyFullNameColumn is not null;
    }

    private bool CanStageLegacyExcel()
    {
        return CanUseDatabase() &&
               draftRowsSourceType == "LEGACY_EXCEL" &&
               LegacyRows.Count > 0 &&
               LegacyFullNameColumn is not null;
    }

    private bool CanRunOcr()
    {
        return !IsBusy && !string.IsNullOrWhiteSpace(OcrFilePath);
    }

    private void ClearOcrDraftRows()
    {
        if (draftRowsSourceType == "OCR")
        {
            LegacyRows.Clear();
        }

        draftRowsSourceType = string.Empty;
        latestOcrResponse = null;
        StageLegacyExcelCommand.NotifyCanExecuteChanged();
    }

    private bool CanStageOcr()
    {
        return CanUseDatabase() &&
               draftRowsSourceType == "OCR" &&
               latestOcrResponse?.IsOk == true &&
               LegacyRows.Count > 0;
    }

    private bool CanResolveLegacySoftDuplicates()
    {
        return CanUseDatabase();
    }

    private bool CanCommitLatestReviewedBatch()
    {
        return CanUseDatabase();
    }

    private bool CanRefresh()
    {
        return CanUseDatabase();
    }

    private bool CanCreateManualBackup()
    {
        return CanUseDatabase();
    }

    private bool CanExport()
    {
        return CanUseDatabase() &&
               !string.IsNullOrWhiteSpace(ExportTemplatePath) &&
               !string.IsNullOrWhiteSpace(ExportPath);
    }

    private bool CanRestoreSelectedBackup()
    {
        return CanUseDatabase() && SelectedBackup is not null && SelectedBackupCanRestore && RestoreConfirmed;
    }

    private bool CanSavePerson()
    {
        return CanUseDatabase() && !string.IsNullOrWhiteSpace(PersonName);
    }

    private bool CanDeleteSelectedPerson()
    {
        return CanUseDatabase() && SelectedPerson is not null;
    }

    private bool CanClearSelectedPerson()
    {
        return SelectedPerson is not null;
    }

    private bool CanRestorePersonById()
    {
        return CanUseDatabase() && !string.IsNullOrWhiteSpace(RestorePersonId);
    }

    private bool CanUseDatabase()
    {
        return !IsBusy &&
               !string.IsNullOrWhiteSpace(DatabasePath) &&
               !string.IsNullOrWhiteSpace(DatabasePassphrase);
    }

    private void ApplyLegacyAnalysis(LegacyExcelAnalysis analysis)
    {
        LegacySheets.Clear();
        foreach (var sheet in analysis.Sheets)
        {
            LegacySheets.Add(sheet);
        }

        LegacyColumns.Clear();
        LegacyColumns.Add(LegacyColumnOption.None);
        foreach (var header in analysis.Headers)
        {
            LegacyColumns.Add(new LegacyColumnOption(header.ColumnNumber, $"{header.ColumnLetter} - {header.Header}"));
        }

        LegacySelectedSheet = analysis.SelectedSheet;
        LegacyHeaderRow = analysis.HeaderRow;
        LegacySttColumn = FindColumn(analysis.Suggestions.SttColumn);
        LegacyFullNameColumn = FindColumn(analysis.Suggestions.FullNameColumn);
        LegacyCitizenIdColumn = FindColumn(analysis.Suggestions.CitizenIdColumn);
        LegacyBirthColumn = FindColumn(analysis.Suggestions.BirthColumn);
        LegacyCurrentAddressColumn = FindColumn(analysis.Suggestions.CurrentAddressColumn);
        LegacyPhoneColumn = FindColumn(analysis.Suggestions.PhoneColumn);
        LegacyRankColumn = FindColumn(analysis.Suggestions.RankColumn);
        LegacyTitleColumn = FindColumn(analysis.Suggestions.TitleColumn);
        LegacyFormerUnitColumn = FindColumn(analysis.Suggestions.FormerUnitColumn);
        LegacyRows.Clear();

        LegacyFullNameColumn ??= LegacyColumnOption.None;
        LegacyCitizenIdColumn ??= LegacyColumnOption.None;
        LegacyBirthColumn ??= LegacyColumnOption.None;
        LegacyCurrentAddressColumn ??= LegacyColumnOption.None;
        LegacyPhoneColumn ??= LegacyColumnOption.None;
        LegacyRankColumn ??= LegacyColumnOption.None;
        LegacyTitleColumn ??= LegacyColumnOption.None;
        LegacyFormerUnitColumn ??= LegacyColumnOption.None;
        LegacySttColumn ??= LegacyColumnOption.None;
        draftRowsSourceType = string.Empty;

        LoadLegacyRowsCommand.NotifyCanExecuteChanged();
        StageLegacyExcelCommand.NotifyCanExecuteChanged();
        StageOcrCommand.NotifyCanExecuteChanged();
    }

    private LegacyColumnOption? FindColumn(int? columnNumber)
    {
        return columnNumber is null
            ? LegacyColumnOption.None
            : LegacyColumns.FirstOrDefault(column => column.ColumnNumber == columnNumber) ?? LegacyColumnOption.None;
    }

    private LegacyExcelMapping BuildLegacyMapping()
    {
        return new LegacyExcelMapping(
            LegacySelectedSheet,
            LegacyHeaderRow,
            LegacySttColumn?.ColumnNumber,
            LegacyFullNameColumn?.ColumnNumber,
            LegacyCitizenIdColumn?.ColumnNumber,
            LegacyBirthColumn?.ColumnNumber,
            LegacyCurrentAddressColumn?.ColumnNumber,
            LegacyPhoneColumn?.ColumnNumber,
            LegacyRankColumn?.ColumnNumber,
            LegacyTitleColumn?.ColumnNumber,
            LegacyFormerUnitColumn?.ColumnNumber);
    }

    private async Task ResolveLegacySoftDuplicatesAsync(string action, string message)
    {
        IsBusy = true;

        try
        {
            await using var dbContext = CreateDbContext();
            await EnsureDatabaseReadyAsync(dbContext);
            var batch = (await dbContext.ImportBatches.ToListAsync())
                .Where(item => item.Status == "PENDING" && (item.SourceType == "LEGACY_EXCEL" || item.SourceType == "OCR"))
                .OrderByDescending(item => item.StartedAt)
                .FirstOrDefault();
            if (batch is null)
            {
                StatusMessage = "Không có lô dữ liệu ngoài đang chờ xử lý.";
                return;
            }

            var conflicts = await dbContext.ImportConflicts
                .Where(conflict =>
                    conflict.ImportBatchId == batch.Id &&
                    conflict.ConflictType == "SOFT_DUPLICATE" &&
                    conflict.Status == "PENDING")
                .ToListAsync();
            foreach (var conflict in conflicts)
            {
                await new MinimalConflictResolver(dbContext).ResolveAsync(conflict.Id, action);
            }

            await new ImportBatchSummaryRefresher(dbContext).RefreshAsync(batch.Id);
            await RefreshAsync();
            StatusMessage = $"{message} Số dòng: {conflicts.Count}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Không xử lý được dòng nghi trùng: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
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
            : $"{restore.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}: {LabelRestoreSummary(restore.Summary)}";
    }

    private static string LabelRestoreSummary(string? summary)
    {
        const string restoredPrefix = "Restored database from backup ";
        if (summary is not null &&
            summary.StartsWith(restoredPrefix, StringComparison.Ordinal) &&
            summary.EndsWith(".", StringComparison.Ordinal))
        {
            var fileName = summary[restoredPrefix.Length..^1];
            return $"Đã phục hồi tệp dữ liệu từ bản sao lưu {fileName}.";
        }

        return summary ?? string.Empty;
    }

    private static string Label(string issueCode)
    {
        return issueCode switch
        {
            "DUPLICATE_CCCD" => "Trùng CCCD",
            "INVALID_CCCD" => "CCCD sai định dạng",
            "MISSING_CCCD" => "Thiếu CCCD",
            "MISSING_FULL_NAME" => "Thiếu họ tên",
            "OCR_WARNING" => "Cảnh báo đọc file",
            _ => issueCode
        };
    }

    private static string LabelImportSource(string sourceType)
    {
        return sourceType switch
        {
            "OFFICIAL_TEMPLATE" => "Mẫu chính thức",
            "LEGACY_EXCEL" => "Excel khác mẫu",
            "OCR" => "Scan/PDF/ảnh",
            _ => sourceType
        };
    }

    private static string LabelBatchStatus(string status)
    {
        return status switch
        {
            "PENDING" => "Chờ lưu",
            "IMPORTED" => "Đã lưu",
            "FAILED" => "Có lỗi",
            _ => status
        };
    }

    private const string AllCitizenIdFilter = "Tất cả";
    private const string MissingCitizenIdFilter = "Thiếu CCCD";
    private const string PresentCitizenIdFilter = "Có CCCD";

    private static string LabelBackupStatus(string status)
    {
        return status switch
        {
            "OK" => "Toàn vẹn",
            "MISSING_FILE" => "Thiếu file",
            "HASH_MISMATCH" => "Sai mã kiểm tra",
            "INVALID_SQLITE" => "Không phải tệp dữ liệu hợp lệ",
            "RESTORED" => "Đã phục hồi",
            _ => status
        };
    }

    private static IReadOnlyList<TemplateFieldItem> BuildTemplateFields(string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return [];
        }

        using var document = JsonDocument.Parse(rawJson);
        var fields = new List<TemplateFieldItem>();
        if (document.RootElement.TryGetProperty("sheet1_cells", out var cells))
        {
            fields.AddRange(cells.EnumerateArray()
            .Where(cell => !ReadBool(cell, "is_hidden") && !string.IsNullOrWhiteSpace(ReadString(cell, "value")))
            .Select(cell => new TemplateFieldItem(
                LabelTemplateField(ReadString(cell, "row6"), ReadString(cell, "row7"), ReadString(cell, "header")),
                ReadString(cell, "value")!)));
        }

        if (document.RootElement.TryGetProperty("legacy_cells", out var legacyCells))
        {
            fields.AddRange(legacyCells.EnumerateArray()
                .Where(cell => !string.IsNullOrWhiteSpace(ReadString(cell, "value")))
                .Select(cell => new TemplateFieldItem(
                    $"Nguồn ngoài / {ReadString(cell, "header") ?? "Trường"}",
                    ReadString(cell, "value")!)));
        }

        AddLegacyField(fields, document.RootElement, "Ngày/năm sinh nguồn ngoài", "legacy_birth_raw");
        AddLegacyField(fields, document.RootElement, "Địa chỉ nguồn ngoài", "legacy_current_address_raw");
        AddLegacyField(fields, document.RootElement, "Số điện thoại nguồn ngoài", "legacy_phone_raw");
        AddLegacyField(fields, document.RootElement, "Cấp bậc nguồn ngoài", "legacy_rank_raw");
        AddLegacyField(fields, document.RootElement, "Chức vụ nguồn ngoài", "legacy_title_raw");
        AddLegacyField(fields, document.RootElement, "Đơn vị cũ nguồn ngoài", "legacy_former_unit_raw");

        return fields;
    }

    private void LoadManualTemplateFieldsFromRawJson(string? rawJson)
    {
        ManualTemplateFields.Clear();
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return;
        }

        using var document = JsonDocument.Parse(rawJson);
        if (!document.RootElement.TryGetProperty("sheet1_cells", out var cells))
        {
            return;
        }

        foreach (var cell in cells.EnumerateArray()
                     .Where(cell => !ReadBool(cell, "is_hidden") && TryReadInt(cell, "column_number", out var columnNumber) &&
                                    !IsCoreManualColumn(columnNumber)))
        {
            ManualTemplateFields.Add(new ManualTemplateFieldItem(
                cell.GetProperty("column_number").GetInt32(),
                ReadString(cell, "column_letter") ?? string.Empty,
                LabelTemplateField(ReadString(cell, "row6"), ReadString(cell, "row7"), ReadString(cell, "header")),
                ReadBool(cell, "is_required"),
                ReadString(cell, "value") ?? string.Empty));
        }
    }

    private string? BuildManualSourceRawJson()
    {
        if (ManualTemplateFields.Count == 0)
        {
            return SelectedPerson?.SourceRawJson;
        }

        var cells = ManualTemplateFields
            .Select(field => new
            {
                column_number = field.ColumnNumber,
                column_letter = field.ColumnLetter,
                header = field.Name,
                row6 = field.Name,
                row7 = string.Empty,
                is_required = field.IsRequired,
                is_hidden = false,
                validation_formula = (string?)null,
                validation_values = Array.Empty<string>(),
                value = Clean(field.Value)
            })
            .ToArray();

        var root = string.IsNullOrWhiteSpace(SelectedPerson?.SourceRawJson)
            ? new JsonObject()
            : JsonNode.Parse(SelectedPerson.SourceRawJson)?.AsObject() ?? new JsonObject();

        root["sheet1_cells"] = JsonSerializer.SerializeToNode(cells);
        return root.ToJsonString();
    }

    private static void AddLegacyField(List<TemplateFieldItem> fields, JsonElement root, string label, string propertyName)
    {
        var value = ReadString(root, propertyName);
        if (!string.IsNullOrWhiteSpace(value))
        {
            fields.Add(new TemplateFieldItem(label, value));
        }
    }

    private static string LabelTemplateField(string? row6, string? row7, string? fallback)
    {
        row6 = Clean(row6);
        row7 = Clean(row7);
        if (row6 is not null && row7 is not null)
        {
            return $"{row6} / {row7}";
        }

        return row6 ?? row7 ?? fallback ?? "Trường";
    }

    private static bool ReadBool(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) &&
               value.ValueKind == JsonValueKind.True;
    }

    private static string? ReadString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) &&
               value.ValueKind != JsonValueKind.Null
            ? Clean(value.GetString())
            : null;
    }

    private static bool TryReadInt(JsonElement element, string name, out int value)
    {
        value = 0;
        return element.TryGetProperty(name, out var property) && property.TryGetInt32(out value);
    }

    private static bool IsCoreManualColumn(int columnNumber)
    {
        return columnNumber is 1 or 2 or 6;
    }

    private static string? Clean(string? value)
    {
        var clean = (value ?? string.Empty).Trim();
        return clean.Length == 0 ? null : clean;
    }

    private static string DefaultRecentDatabasePathFile()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ReserveForce",
            "recent-database.txt");
    }

    private static string? ReadRecentDatabasePath(string path)
    {
        return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
    }

    private void SaveRecentDatabasePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(recentDatabasePathFile))!);
            File.WriteAllText(recentDatabasePathFile, value.Trim());
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private string BackupDirectory()
    {
        return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!, "backups");
    }

    private ReserveForceDbContext CreateDbContext()
    {
        return new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(DatabasePath, DatabasePassphrase));
    }

    private async Task EnsureDatabaseReadyAsync(ReserveForceDbContext dbContext)
    {
        await new DatabaseSchemaMigrator(dbContext, BackupDirectory()).MigrateAsync();
    }
}

public sealed record BackupListItem(string Id, string Type, string FileName, string CreatedAt, string IntegrityStatus);
public sealed record PersonnelPreviewItem(
    string Id,
    string FullName,
    string MaskedCitizenId,
    string CreatedAt,
    string? SourceRawJson,
    IReadOnlyList<TemplateFieldItem> TemplateFields);

public sealed record TemplateFieldItem(string Name, string Value);

public sealed record LegacyColumnOption(int? ColumnNumber, string Label)
{
    public static LegacyColumnOption None { get; } = new(null, "(Không dùng)");
    public override string ToString() => Label;
}

public sealed partial class LegacyDraftRowItem : ObservableObject
{
    private readonly IReadOnlyList<LegacyExcelCell> cells;

    public LegacyDraftRowItem(LegacyExcelDraftRow row)
    {
        cells = row.Cells;
        RowNumber = row.RowNumber;
        Stt = row.Stt ?? string.Empty;
        FullName = row.FullName;
        CitizenId = row.CitizenId ?? string.Empty;
        Birth = row.Birth ?? string.Empty;
        CurrentAddress = row.CurrentAddress ?? string.Empty;
        Phone = row.Phone ?? string.Empty;
        Rank = row.Rank ?? string.Empty;
        Title = row.Title ?? string.Empty;
        FormerUnit = row.FormerUnit ?? string.Empty;
    }

    public int RowNumber { get; }

    [ObservableProperty]
    private string stt = string.Empty;

    [ObservableProperty]
    private string fullName = string.Empty;

    [ObservableProperty]
    private string citizenId = string.Empty;

    [ObservableProperty]
    private string birth = string.Empty;

    [ObservableProperty]
    private string currentAddress = string.Empty;

    [ObservableProperty]
    private string phone = string.Empty;

    [ObservableProperty]
    private string rank = string.Empty;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string formerUnit = string.Empty;

    public LegacyExcelDraftRow ToDraftRow()
    {
        var patchedCells = cells.Select(cell => cell.MappedField switch
        {
            "stt" => cell with { Value = Stt },
            "full_name" => cell with { Value = FullName },
            "citizen_id" => cell with { Value = CitizenId },
            "birth" => cell with { Value = Birth },
            "current_address" => cell with { Value = CurrentAddress },
            "phone" => cell with { Value = Phone },
            "rank" => cell with { Value = Rank },
            "title" => cell with { Value = Title },
            "former_unit" => cell with { Value = FormerUnit },
            _ => cell
        }).ToArray();

        return new LegacyExcelDraftRow(
            RowNumber,
            Stt,
            FullName,
            CitizenId,
            Birth,
            CurrentAddress,
            Phone,
            Rank,
            Title,
            FormerUnit,
            patchedCells);
    }
}

public sealed partial class ManualTemplateFieldItem(
    int columnNumber,
    string columnLetter,
    string name,
    bool isRequired,
    string value) : ObservableObject
{
    public int ColumnNumber { get; } = columnNumber;
    public string ColumnLetter { get; } = columnLetter;
    public string Name { get; } = name;
    public bool IsRequired { get; } = isRequired;

    [ObservableProperty]
    private string value = value;
}
