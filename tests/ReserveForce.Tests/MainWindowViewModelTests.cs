using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ReserveForce.App.ViewModels;
using ReserveForce.Data;
using ReserveForce.Import;
using ReserveForce.Template;

namespace ReserveForce.Tests;

public sealed class MainWindowViewModelTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();
    private const string TestPassphrase = "ui-test-passphrase";

    [Fact]
    public void RefreshIsDisabledUntilPassphraseIsProvided()
    {
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db")
        };

        Assert.False(viewModel.RefreshCommand.CanExecute(null));
    }

    [Fact]
    public void DatabasePathIsRememberedAcrossViewModelInstances()
    {
        var settingsPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}", "recent-database.txt");
        var databasePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

        try
        {
            new MainWindowViewModel(settingsPath)
            {
                DatabasePath = databasePath,
                DatabasePassphrase = "not-saved"
            };

            var reloaded = new MainWindowViewModel(settingsPath);

            Assert.Equal(databasePath, reloaded.DatabasePath);
            Assert.Equal(string.Empty, reloaded.DatabasePassphrase);
            Assert.Equal(databasePath, File.ReadAllText(settingsPath));
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(settingsPath)!, recursive: true);
        }
    }

    [Fact]
    public async Task RefreshReadsAggregateStatusWithoutPersonnelDetails()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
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

        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();

        Assert.Equal(1, viewModel.PersonnelCount);
        Assert.Equal(1, viewModel.BatchCount);
        Assert.Equal(1, viewModel.BackupCount);
        Assert.Equal(1, viewModel.AuditCount);
        Assert.Equal("Đã cập nhật tổng quan.", viewModel.StatusMessage);
        Assert.Contains("Mẫu chính thức", viewModel.LatestBatch);
        Assert.Contains("Đã lưu", viewModel.LatestBatch);
        Assert.Equal("Không có lỗi hoặc cảnh báo.", viewModel.IssueSummary);
        Assert.Equal("Chưa có lần phục hồi nào.", viewModel.LatestRestore);
        Assert.DoesNotContain("TEST PERSON", viewModel.LatestBatch);
        Assert.Single(viewModel.Backups);
        Assert.True(viewModel.HasBackups);
        Assert.False(viewModel.HasNoBackups);
        Assert.Equal("Sai mã kiểm tra", viewModel.Backups.Single().IntegrityStatus);
    }

    [Fact]
    public async Task DatabaseCommandsUsePassphraseWhenProvided()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        const string passphrase = "ui-passphrase";
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = databasePath
        };

        try
        {
            viewModel.DatabasePassphrase = passphrase;
            await viewModel.RefreshAsync();

            Assert.Equal("Đã cập nhật tổng quan.", viewModel.StatusMessage);
            await AssertCannotOpenAsync(databasePath, null);
            await AssertCannotOpenAsync(databasePath, "wrong-passphrase");
        }
        finally
        {
            DeleteSqliteFiles(databasePath);
        }
    }

    [Fact]
    public async Task RefreshShowsFirstFiftyPeopleWithMaskedCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        for (var i = 0; i < 51; i++)
        {
            database.Context.QuanNhan.Add(new QuanNhan
            {
                FullName = $"PERSON {i:00}",
                FullNameNormalized = $"PERSON {i:00}",
                CitizenIdNormalized = $"00000000{i:0000}",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddDays(i)
            });
        }
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();

        Assert.Equal(50, viewModel.People.Count);
        Assert.Equal("PERSON 00", viewModel.People.First().FullName);
        Assert.Equal("****0000", viewModel.People.First().MaskedCitizenId);
        Assert.DoesNotContain(viewModel.People, person => person.MaskedCitizenId.Contains("000000000000", StringComparison.Ordinal));
        Assert.DoesNotContain(viewModel.People, person => person.FullName == "PERSON 50");
    }

    [Fact]
    public async Task SelectedPersonExposesReadOnlyMaskedDetail()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "SELECTED PERSON",
            FullNameNormalized = "SELECTED PERSON",
            CitizenIdNormalized = "123456789999",
            CreatedAt = new DateTimeOffset(2026, 2, 3, 0, 0, 0, TimeSpan.Zero)
        });
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.SelectedPerson = viewModel.People.Single();

        Assert.Equal("SELECTED PERSON", viewModel.SelectedPerson.FullName);
        Assert.Equal("****9999", viewModel.SelectedPerson.MaskedCitizenId);
        Assert.Equal("2026-02-03", viewModel.SelectedPerson.CreatedAt);
    }

    [Fact]
    public async Task SelectedPersonExposesStoredTemplateFields()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "SELECTED PERSON",
            FullNameNormalized = "SELECTED PERSON",
            CitizenIdNormalized = "123456789999",
            SourceRawJson = """
                            {
                                "sheet1_cells": [
                                    {"row6": "Hạng dự bị *", "row7": null, "is_hidden": false, "value": "Hạng một"},
                                    {"row6": "Mã hạng dự bị", "row7": null, "is_hidden": true, "value": "01"},
                                    {"row6": "Quê quán", "row7": "Tỉnh thành", "is_hidden": false, "value": "Hà Nội"}
                                ]
                            }
                            """
        });
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.SelectedPerson = viewModel.People.Single();

        Assert.Contains(viewModel.SelectedPerson.TemplateFields,
            field => field.Name == "Hạng dự bị *" && field.Value == "Hạng một");
        Assert.Contains(viewModel.SelectedPerson.TemplateFields,
            field => field.Name == "Quê quán / Tỉnh thành" && field.Value == "Hà Nội");
        Assert.DoesNotContain(viewModel.SelectedPerson.TemplateFields,
            field => field.Name == "Mã hạng dự bị");
    }

    [Fact]
    public async Task SelectedPersonExposesTopLevelLegacyFields()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "LEGACY PERSON",
            FullNameNormalized = "LEGACY PERSON",
            SourceRawJson = """
                            {
                                "legacy_phone_raw": "0900000000",
                                "legacy_birth_raw": "1950"
                            }
                            """
        });
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.SelectedPerson = viewModel.People.Single();

        Assert.Contains(viewModel.SelectedPerson.TemplateFields,
            field => field.Name == "Số điện thoại nguồn ngoài" && field.Value == "0900000000");
        Assert.Contains(viewModel.SelectedPerson.TemplateFields,
            field => field.Name == "Ngày/năm sinh nguồn ngoài" && field.Value == "1950");
    }

    [Fact]
    public async Task PersonnelSearchFiltersByNameOrLastFourCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("ALPHA PERSON", "123456780001"));
        database.Context.QuanNhan.Add(Person("BRAVO PERSON", "123456789999"));
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.PersonnelSearch = "alpha";
        await WaitForPeopleAsync(viewModel, "ALPHA PERSON");

        Assert.Equal("ALPHA PERSON", viewModel.People.Single().FullName);

        viewModel.PersonnelSearch = "9999";
        await WaitForPeopleAsync(viewModel, "BRAVO PERSON");

        Assert.Equal("BRAVO PERSON", viewModel.People.Single().FullName);
        Assert.Equal("****9999", viewModel.People.Single().MaskedCitizenId);
    }

    [Fact]
    public async Task PersonnelSearchClearsSelectedPersonWhenHidden()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("ALPHA PERSON", "123456780001"));
        database.Context.QuanNhan.Add(Person("BRAVO PERSON", "123456789999"));
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.SelectedPerson = viewModel.People.Single(person => person.FullName == "BRAVO PERSON");
        viewModel.PersonnelSearch = "alpha";
        await WaitForPeopleAsync(viewModel, "ALPHA PERSON");

        Assert.Null(viewModel.SelectedPerson);
    }

    [Fact]
    public async Task RefreshShowsPeopleEmptyStateWhenNoRowsExist()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();

        Assert.Empty(viewModel.People);
        Assert.True(viewModel.HasNoPeople);
        Assert.Equal("Không có hồ sơ phù hợp.", viewModel.PeopleEmptyMessage);
    }

    [Fact]
    public async Task PersonnelSearchShowsEmptyStateWhenNoRowsMatch()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("ALPHA PERSON", "123456780001"));
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.PersonnelSearch = "missing";
        await WaitForPeopleEmptyAsync(viewModel);

        Assert.Empty(viewModel.People);
        Assert.True(viewModel.HasNoPeople);
    }

    [Fact]
    public async Task RefreshShowsAggregateIssueSummary()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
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

        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();

        Assert.Contains("Thiếu CCCD: 1", viewModel.IssueSummary);
        Assert.Contains("CCCD sai định dạng: 1", viewModel.IssueSummary);
    }

    [Fact]
    public async Task RefreshShowsLatestRestoreAuditSummary()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.AuditLogs.Add(new AuditLog
        {
            Action = "RESTORE_COMPLETED",
            EntityType = "import_backup",
            EntityId = "old",
            Summary = "Old restore.",
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-5)
        });
        database.Context.AuditLogs.Add(new AuditLog
        {
            Action = "RESTORE_COMPLETED",
            EntityType = "import_backup",
            EntityId = "new",
            Summary = "Restored database from backup newest.rfbackup.",
            CreatedAt = DateTimeOffset.UtcNow
        });
        await database.Context.SaveChangesAsync();

        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();

        Assert.Contains("Đã phục hồi tệp dữ liệu từ bản sao lưu newest.rfbackup.", viewModel.LatestRestore);
        Assert.DoesNotContain("Old restore.", viewModel.LatestRestore);
    }

    [Fact]
    public async Task CreateManualBackupCreatesRefreshesAndShowsValidIntegrity()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var viewModel = ViewModelFor(database);

        await viewModel.CreateManualBackupAsync();

        Assert.StartsWith("Đã tạo bản sao lưu thủ công: ", viewModel.StatusMessage);
        Assert.Single(viewModel.Backups);
        Assert.Equal("MANUAL", viewModel.Backups.Single().Type);
        Assert.Equal("Toàn vẹn", viewModel.Backups.Single().IntegrityStatus);
        Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(database.Path)!, "backups", viewModel.Backups.Single().FileName)));
    }

    [Fact]
    public async Task RestoreRequiresValidPreflightAndExplicitConfirmation()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var backup = new ImportBackup
        {
            BackupFileName = "broken.rfbackup",
            BackupPath = database.Path,
            BackupFileHash = "wrong",
            BackupType = "MANUAL"
        };
        database.Context.ImportBackups.Add(backup);
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.SelectedBackup = viewModel.Backups.Single();
        await WaitForPreflightAsync(viewModel);
        viewModel.RestoreConfirmed = true;

        Assert.False(viewModel.SelectedBackupCanRestore);
        Assert.False(viewModel.RestoreSelectedBackupCommand.CanExecute(null));
        Assert.Contains("Sai mã kiểm tra", viewModel.RestorePreflightStatus);
    }

    [Fact]
    public async Task ConfirmedRestoreRestoresSelectedBackup()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("ORIGINAL"));
        await database.Context.SaveChangesAsync();
        var backup = await new ManualBackupService(database.Context, Path.Combine(Path.GetDirectoryName(database.Path)!, "backups"))
            .CreateAsync();

        database.Context.QuanNhan.RemoveRange(database.Context.QuanNhan);
        database.Context.QuanNhan.Add(Person("CHANGED"));
        await database.Context.SaveChangesAsync();

        var viewModel = ViewModelFor(database);
        await viewModel.RefreshAsync();
        viewModel.SelectedBackup = viewModel.Backups.Single(item => item.Id == backup.Id);
        await WaitForPreflightAsync(viewModel);

        Assert.True(viewModel.SelectedBackupCanRestore);
        Assert.False(viewModel.RestoreSelectedBackupCommand.CanExecute(null));

        viewModel.RestoreConfirmed = true;
        Assert.True(viewModel.RestoreSelectedBackupCommand.CanExecute(null));
        await viewModel.RestoreSelectedBackupAsync();

        database.Context.ChangeTracker.Clear();
        Assert.Equal("Đã phục hồi tệp dữ liệu từ bản sao lưu.", viewModel.StatusMessage);
        Assert.Equal("ORIGINAL", database.Context.QuanNhan.Single().FullName);
    }

    [OfficialWorkbookFact]
    public async Task ReviewImportThenCommitLatestBatchRunsHappyPath()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var viewModel = ViewModelFor(database);
        viewModel.WorkbookPath = WorkbookPath;

        await viewModel.ReviewImportAsync();
        database.Context.ChangeTracker.Clear();

        Assert.Equal("Đã rà soát mẫu chính thức. Dữ liệu đang chờ lưu.", viewModel.StatusMessage);
        Assert.Equal(0, await database.Context.QuanNhan.CountAsync());
        Assert.Equal("PENDING", (await database.Context.ImportBatches.SingleAsync()).Status);

        await viewModel.CommitLatestTemplateBatchAsync();
        database.Context.ChangeTracker.Clear();

        Assert.Equal("Đã lưu lô mẫu chính thức.", viewModel.StatusMessage);
        Assert.Equal("IMPORTED", (await database.Context.ImportBatches.SingleAsync()).Status);
        Assert.Equal(285, await database.Context.QuanNhan.CountAsync());
        Assert.Contains(viewModel.Backups, backup => backup.Type == "BEFORE_IMPORT");
    }

    [Fact]
    public async Task TemplateCommitDoesNotCommitLegacyBatch()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.ImportBatches.Add(new ImportBatch
        {
            SourceType = "LEGACY_EXCEL",
            Status = "PENDING",
            StartedAt = DateTimeOffset.UtcNow
        });
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.CommitLatestTemplateBatchAsync();
        database.Context.ChangeTracker.Clear();

        Assert.Equal("Không có lô mẫu chính thức đang chờ lưu.", viewModel.StatusMessage);
        Assert.Equal("PENDING", (await database.Context.ImportBatches.SingleAsync()).Status);
    }

    [Fact]
    public async Task SaveDeleteAndRestorePersonCommandsRunCrudPath()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var viewModel = ViewModelFor(database);
        viewModel.PersonName = "ALPHA PERSON";
        viewModel.PersonCitizenId = "123456780001";

        await viewModel.SavePersonAsync();
        database.Context.ChangeTracker.Clear();
        var personId = (await database.Context.QuanNhan.SingleAsync()).Id;

        await viewModel.RefreshAsync();
        viewModel.SelectedPerson = viewModel.People.Single();
        viewModel.PersonName = "BRAVO PERSON";
        await viewModel.SavePersonAsync();
        viewModel.SelectedPerson = viewModel.People.Single();
        await viewModel.DeleteSelectedPersonAsync();
        database.Context.ChangeTracker.Clear();

        Assert.NotNull((await database.Context.QuanNhan.SingleAsync()).DeletedAt);
        Assert.True(viewModel.HasNoPeople);

        viewModel.RestorePersonId = personId;
        await viewModel.RestorePersonByIdAsync();
        database.Context.ChangeTracker.Clear();

        Assert.Null((await database.Context.QuanNhan.SingleAsync()).DeletedAt);
        Assert.Equal("BRAVO PERSON", (await database.Context.QuanNhan.SingleAsync()).FullName);
        Assert.Contains(viewModel.People, person => person.FullName == "BRAVO PERSON");
    }

    [OfficialWorkbookFact]
    public async Task ManualPersonCanStoreTemplateExtraFields()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var viewModel = ViewModelFor(database);
        viewModel.ExportTemplatePath = WorkbookPath;

        await viewModel.LoadManualTemplateFieldsAsync();
        var jobField = viewModel.ManualTemplateFields.Single(field => field.Name == "Nghề nghiệp hiện nay");
        jobField.Value = "LDPT";
        viewModel.PersonName = "ALPHA PERSON";
        viewModel.PersonCitizenId = "123456780001";

        await viewModel.SavePersonAsync();
        database.Context.ChangeTracker.Clear();

        var person = await database.Context.QuanNhan.SingleAsync();
        using var document = JsonDocument.Parse(person.SourceRawJson!);
        var savedJob = document.RootElement.GetProperty("sheet1_cells")
            .EnumerateArray()
            .Single(cell => cell.GetProperty("header").GetString() == "Nghề nghiệp hiện nay");
        Assert.Equal("LDPT", savedJob.GetProperty("value").GetString());
        Assert.DoesNotContain(document.RootElement.GetProperty("sheet1_cells").EnumerateArray(),
            cell => cell.GetProperty("column_number").GetInt32() is 1 or 2 or 6);
    }

    [Fact]
    public async Task ManualEditPreservesLegacySourceMetadata()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "LEGACY PERSON",
            FullNameNormalized = "LEGACY PERSON",
            SourceRawJson = """
                            {
                                "source_type": "LEGACY_EXCEL",
                                "legacy_phone_raw": "0900000000",
                                "legacy_cells": [
                                    {"header": "Số điện thoại", "value": "0900000000"}
                                ],
                                "sheet1_cells": [
                                    {"column_number": 45, "column_letter": "AS", "header": "Cấp bậc", "row6": "Cấp bậc", "row7": "", "is_required": false, "is_hidden": false, "value": "Đại tá"}
                                ]
                            }
                            """
        });
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.SelectedPerson = viewModel.People.Single();
        viewModel.ManualTemplateFields.Single().Value = "Thượng tá";
        await viewModel.SavePersonAsync();
        database.Context.ChangeTracker.Clear();

        using var document = JsonDocument.Parse((await database.Context.QuanNhan.SingleAsync()).SourceRawJson!);
        Assert.Equal("LEGACY_EXCEL", document.RootElement.GetProperty("source_type").GetString());
        Assert.Equal("0900000000", document.RootElement.GetProperty("legacy_phone_raw").GetString());
        Assert.Equal("0900000000", document.RootElement.GetProperty("legacy_cells")[0].GetProperty("value").GetString());
        Assert.Equal("Thượng tá", document.RootElement.GetProperty("sheet1_cells")[0].GetProperty("value").GetString());
    }

    [Fact]
    public async Task ClearSelectedPersonReturnsEditorToCreateMode()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var viewModel = ViewModelFor(database);
        viewModel.PersonName = "ALPHA PERSON";
        viewModel.PersonCitizenId = "123456780001";

        await viewModel.SavePersonAsync();
        viewModel.SelectedPerson = viewModel.People.Single();

        viewModel.ClearSelectedPerson();

        Assert.Null(viewModel.SelectedPerson);
        Assert.Equal(string.Empty, viewModel.PersonName);
        Assert.Equal(string.Empty, viewModel.PersonCitizenId);
        Assert.Equal(string.Empty, viewModel.RestorePersonId);
    }

    [Fact]
    public async Task LegacyExcelReviewRequiresWarningConfirmationBeforeCommit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var viewModel = ViewModelFor(database);
        viewModel.LegacyWorkbookPath = CreateLegacyWorkbook();

        await viewModel.AnalyzeLegacyExcelAsync();
        await viewModel.LoadLegacyRowsAsync();
        viewModel.LegacyRows.Single().CitizenId = string.Empty;
        await viewModel.StageLegacyExcelAsync();
        await viewModel.CommitLatestLegacyBatchAsync();

        Assert.Contains("Đánh dấu đã xem cảnh báo", viewModel.StatusMessage);
        Assert.Equal(0, await database.Context.QuanNhan.CountAsync());

        viewModel.ImportWarningsReviewed = true;
        await viewModel.CommitLatestLegacyBatchAsync();
        database.Context.ChangeTracker.Clear();

        Assert.Equal("Đã lưu lô Excel khác mẫu.", viewModel.StatusMessage);
        Assert.Single(await database.Context.QuanNhan.ToListAsync());
    }

    [Fact]
    public async Task OcrReviewStagesEditableRowsBeforeCommit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        await File.WriteAllTextAsync(sourcePath, "fake image placeholder");
        var viewModel = ViewModelFor(database, new StaticOcrAnalyzer(OcrResponse()));
        viewModel.OcrFilePath = sourcePath;

        try
        {
            await viewModel.RunOcrAsync();

            Assert.Contains("Đã đọc 1 dòng nháp", viewModel.StatusMessage);
            Assert.Single(viewModel.LegacyRows);
            Assert.Contains("Trang 1", viewModel.OcrSourceText);

            viewModel.LegacyRows.Single().Title = "Chỉ huy trưởng";
            await viewModel.StageOcrAsync();
            await viewModel.CommitLatestOcrBatchAsync();

            Assert.Contains("Đánh dấu đã xem cảnh báo", viewModel.StatusMessage);
            Assert.Equal(0, await database.Context.QuanNhan.CountAsync());

            viewModel.ImportWarningsReviewed = true;
            await viewModel.CommitLatestOcrBatchAsync();
            database.Context.ChangeTracker.Clear();

            Assert.Equal("Đã lưu lô dữ liệu scan/PDF/ảnh.", viewModel.StatusMessage);
            var person = await database.Context.QuanNhan.SingleAsync();
            Assert.Equal("Nguyen Van A", person.FullName);
            using var document = JsonDocument.Parse(person.SourceRawJson!);
            Assert.Equal("OCR", document.RootElement.GetProperty("source_type").GetString());
            Assert.Equal("Chỉ huy trưởng", document.RootElement.GetProperty("legacy_title_raw").GetString());
            Assert.Equal("Chỉ huy trưởng", document.RootElement.GetProperty("sheet1_cells")[5].GetProperty("value").GetString());
            Assert.Equal(0.88, document.RootElement.GetProperty("ocr_meta").GetProperty("confidence").GetDouble());
        }
        finally
        {
            File.Delete(sourcePath);
        }
    }

    [Fact]
    public async Task OcrErrorDoesNotCreatePendingBatch()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        await File.WriteAllTextAsync(sourcePath, "fake image placeholder");
        var viewModel = ViewModelFor(database, new StaticOcrAnalyzer(new OcrSidecarResponse
        {
            Status = "error",
            Errors = ["missing_vietocr", "missing_ragflow_deepdoc_root"]
        }));
        viewModel.OcrFilePath = sourcePath;

        try
        {
            await viewModel.RunOcrAsync();

            Assert.Contains("Không đọc được file", viewModel.StatusMessage);
            Assert.Empty(viewModel.LegacyRows);
            Assert.Equal(0, await database.Context.ImportBatches.CountAsync());
            Assert.False(viewModel.StageOcrCommand.CanExecute(null));
        }
        finally
        {
            File.Delete(sourcePath);
        }
    }

    [Fact]
    public async Task CitizenIdFilterShowsMissingAndPresentPeople()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("MISSING CCCD"));
        database.Context.QuanNhan.Add(Person("HAS CCCD", "123456780001"));
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);

        await viewModel.RefreshAsync();
        viewModel.SelectedCitizenIdFilter = "Thiếu CCCD";
        await WaitForPeopleAsync(viewModel, "MISSING CCCD");

        Assert.Single(viewModel.People);
        Assert.Equal("MISSING CCCD", viewModel.People.Single().FullName);

        viewModel.SelectedCitizenIdFilter = "Có CCCD";
        await WaitForPeopleAsync(viewModel, "HAS CCCD");

        Assert.Single(viewModel.People);
        Assert.Equal("HAS CCCD", viewModel.People.Single().FullName);
    }

    [OfficialWorkbookFact]
    public async Task ExportWarnsWhenPeopleMissingCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("MISSING CCCD"));
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);
        viewModel.WorkbookPath = WorkbookPath;
        viewModel.ExportTemplatePath = WorkbookPath;
        viewModel.ExportPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");

        await viewModel.ExportAsync();

        Assert.Contains("thiếu CCCD", viewModel.StatusMessage);
        using var workbook = new XLWorkbook(viewModel.ExportPath);
        Assert.Equal(string.Empty, workbook.Worksheet("1.Thông tin chung").Cell(8, 2).GetString());
        File.Delete(viewModel.ExportPath);
    }

    [OfficialWorkbookFact]
    public async Task ExportUsesSeparateOfficialTemplatePath()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("LEGACY IMPORTED", "123456780001"));
        await database.Context.SaveChangesAsync();
        var viewModel = ViewModelFor(database);
        viewModel.LegacyWorkbookPath = CreateLegacyWorkbook();
        viewModel.ExportTemplatePath = WorkbookPath;
        viewModel.ExportPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");

        await viewModel.ExportAsync();

        Assert.Equal("Đã xuất 1 hồ sơ vào mẫu chính thức.", viewModel.StatusMessage);
        Assert.True(OfficialTemplateDetector.IsOfficialTemplate(viewModel.ExportPath));
        File.Delete(viewModel.ExportPath);
        File.Delete(viewModel.LegacyWorkbookPath);
    }

    private static async Task WaitForPreflightAsync(MainWindowViewModel viewModel)
    {
        for (var i = 0; i < 50 && viewModel.RestorePreflightStatus == "Đang kiểm tra bản sao lưu..."; i++)
        {
            await Task.Delay(20);
        }
    }

    private static async Task WaitForPeopleAsync(MainWindowViewModel viewModel, string fullName)
    {
        for (var i = 0; i < 50 && !viewModel.People.Any(person => person.FullName == fullName); i++)
        {
            await Task.Delay(20);
        }
    }

    private static async Task WaitForPeopleEmptyAsync(MainWindowViewModel viewModel)
    {
        for (var i = 0; i < 50 && !viewModel.HasNoPeople; i++)
        {
            await Task.Delay(20);
        }
    }

    private static QuanNhan Person(string fullName)
    {
        return new QuanNhan
        {
            FullName = fullName,
            FullNameNormalized = fullName
        };
    }

    private static QuanNhan Person(string fullName, string citizenId)
    {
        return new QuanNhan
        {
            FullName = fullName,
            FullNameNormalized = fullName,
            CitizenIdNormalized = citizenId
        };
    }

    private static MainWindowViewModel ViewModelFor(SqliteTestDatabase database)
    {
        return ViewModelFor(database, new StaticOcrAnalyzer(new OcrSidecarResponse()));
    }

    private static MainWindowViewModel ViewModelFor(SqliteTestDatabase database, IOcrDocumentAnalyzer analyzer)
    {
        return new MainWindowViewModel(DefaultRecentPath(), analyzer)
        {
            DatabasePath = database.Path,
            DatabasePassphrase = TestPassphrase
        };
    }

    private static string DefaultRecentPath()
    {
        return Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-recent-database.txt");
    }

    private static OcrSidecarResponse OcrResponse()
    {
        return new OcrSidecarResponse
        {
            Status = "ok",
            SourceKind = "image",
            Engine = new OcrEngineInfo
            {
                SidecarVersion = "0.1",
                OcrRecognizer = "vietocr-seq2seq",
                LayoutEngine = "deepdoc-dla",
                TableEngine = "deepdoc-tsr"
            },
            Pages =
            [
                new OcrPage
                {
                    PageNumber = 1,
                    ParseMode = "ocr",
                    PlainText = "Nguyen Van A 1950"
                }
            ],
            DraftRows =
            [
                new OcrDraftRow
                {
                    RowNumberHint = 1,
                    FullNameRaw = "Nguyen Van A",
                    LegacyBirthRaw = "1950",
                    LegacyCurrentAddressRaw = "1 Test",
                    LegacyPhoneRaw = "0900000000",
                    LegacyRankRaw = "Đại tá",
                    LegacyTitleRaw = "Trưởng phòng",
                    LegacyFormerUnitRaw = "Đơn vị cũ",
                    SourceText = "Nguyen Van A 1950",
                    Warnings = ["low_confidence_title"],
                    OcrMeta = new OcrRowMeta
                    {
                        PageNumber = 1,
                        Confidence = 0.88
                    }
                }
            ]
        };
    }

    private sealed class StaticOcrAnalyzer(OcrSidecarResponse response) : IOcrDocumentAnalyzer
    {
        public Task<OcrSidecarResponse> AnalyzeAsync(OcrSidecarRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(response);
        }
    }

    private static async Task AssertCannotOpenAsync(string path, string? passphrase)
    {
        await using var context = new ReserveForceDbContext(
            ReserveForceDbContextOptions.CreateSqlite(path, passphrase));
        await Assert.ThrowsAnyAsync<Exception>(() => context.QuanNhan.CountAsync());
    }

    private static void DeleteSqliteFiles(string path)
    {
        File.Delete(path);
        File.Delete($"{path}-wal");
        File.Delete($"{path}-shm");
    }

    private static string CreateLegacyWorkbook()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("1.DANH SÁCH TỔNG");
        sheet.Cell(1, 1).Value = "PHỤ LỤC";
        sheet.Cell(4, 1).Value = "TT";
        sheet.Cell(4, 2).Value = "Họ và tên";
        sheet.Cell(4, 3).Value = "Năm sinh";
        sheet.Cell(4, 11).Value = "Địa chỉ sau sát nhập";
        sheet.Cell(4, 15).Value = "Số điện thoại";
        sheet.Cell(5, 1).Value = "1. Đại tá:";
        sheet.Cell(6, 1).Value = 1;
        sheet.Cell(6, 2).Value = "Nguyen Van A";
        sheet.Cell(6, 3).Value = "1950";
        sheet.Cell(6, 11).Value = "1 Test";
        sheet.Cell(6, 15).Value = "0900000000";
        workbook.SaveAs(path);
        return path;
    }
}
