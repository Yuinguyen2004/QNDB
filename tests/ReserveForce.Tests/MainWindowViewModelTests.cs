using ReserveForce.App.ViewModels;
using ReserveForce.Data;
using ReserveForce.Import;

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
        Assert.Equal("Chưa có lần phục hồi nào.", viewModel.LatestRestore);
        Assert.DoesNotContain("TEST PERSON", viewModel.LatestBatch);
        Assert.Single(viewModel.Backups);
        Assert.True(viewModel.HasBackups);
        Assert.False(viewModel.HasNoBackups);
        Assert.Equal("Sai mã kiểm tra", viewModel.Backups.Single().IntegrityStatus);
    }

    [Fact]
    public async Task RefreshShowsFirstFiftyPeopleWithMaskedCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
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
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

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
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(new QuanNhan
        {
            FullName = "SELECTED PERSON",
            FullNameNormalized = "SELECTED PERSON",
            CitizenIdNormalized = "123456789999",
            CreatedAt = new DateTimeOffset(2026, 2, 3, 0, 0, 0, TimeSpan.Zero)
        });
        await database.Context.SaveChangesAsync();
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

        await viewModel.RefreshAsync();
        viewModel.SelectedPerson = viewModel.People.Single();

        Assert.Equal("SELECTED PERSON", viewModel.SelectedPerson.FullName);
        Assert.Equal("****9999", viewModel.SelectedPerson.MaskedCitizenId);
        Assert.Equal("2026-02-03", viewModel.SelectedPerson.CreatedAt);
    }

    [Fact]
    public async Task PersonnelSearchFiltersByNameOrLastFourCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(Person("ALPHA PERSON", "123456780001"));
        database.Context.QuanNhan.Add(Person("BRAVO PERSON", "123456789999"));
        await database.Context.SaveChangesAsync();
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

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
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(Person("ALPHA PERSON", "123456780001"));
        database.Context.QuanNhan.Add(Person("BRAVO PERSON", "123456789999"));
        await database.Context.SaveChangesAsync();
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

        await viewModel.RefreshAsync();
        viewModel.SelectedPerson = viewModel.People.Single(person => person.FullName == "BRAVO PERSON");
        viewModel.PersonnelSearch = "alpha";
        await WaitForPeopleAsync(viewModel, "ALPHA PERSON");

        Assert.Null(viewModel.SelectedPerson);
    }

    [Fact]
    public async Task RefreshShowsPeopleEmptyStateWhenNoRowsExist()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

        await viewModel.RefreshAsync();

        Assert.Empty(viewModel.People);
        Assert.True(viewModel.HasNoPeople);
        Assert.Equal("Không có hồ sơ phù hợp.", viewModel.PeopleEmptyMessage);
    }

    [Fact]
    public async Task PersonnelSearchShowsEmptyStateWhenNoRowsMatch()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(Person("ALPHA PERSON", "123456780001"));
        await database.Context.SaveChangesAsync();
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

        await viewModel.RefreshAsync();
        viewModel.PersonnelSearch = "missing";
        await WaitForPeopleEmptyAsync(viewModel);

        Assert.Empty(viewModel.People);
        Assert.True(viewModel.HasNoPeople);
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

    [Fact]
    public async Task RefreshShowsLatestRestoreAuditSummary()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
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

        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

        await viewModel.RefreshAsync();

        Assert.Contains("Restored database from backup newest.rfbackup.", viewModel.LatestRestore);
        Assert.DoesNotContain("Old restore.", viewModel.LatestRestore);
    }

    [Fact]
    public async Task CreateManualBackupCreatesRefreshesAndShowsValidIntegrity()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

        await viewModel.CreateManualBackupAsync();

        Assert.StartsWith("Đã tạo backup thủ công: ", viewModel.StatusMessage);
        Assert.Single(viewModel.Backups);
        Assert.Equal("MANUAL", viewModel.Backups.Single().Type);
        Assert.Equal("Toàn vẹn", viewModel.Backups.Single().IntegrityStatus);
        Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(database.Path)!, "backups", viewModel.Backups.Single().FileName)));
    }

    [Fact]
    public async Task RestoreRequiresValidPreflightAndExplicitConfirmation()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backup = new ImportBackup
        {
            BackupFileName = "broken.rfbackup",
            BackupPath = database.Path,
            BackupFileHash = "wrong",
            BackupType = "MANUAL"
        };
        database.Context.ImportBackups.Add(backup);
        await database.Context.SaveChangesAsync();
        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };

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
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(Person("ORIGINAL"));
        await database.Context.SaveChangesAsync();
        var backup = await new ManualBackupService(database.Context, Path.Combine(Path.GetDirectoryName(database.Path)!, "backups"))
            .CreateAsync();

        database.Context.QuanNhan.RemoveRange(database.Context.QuanNhan);
        database.Context.QuanNhan.Add(Person("CHANGED"));
        await database.Context.SaveChangesAsync();

        var viewModel = new MainWindowViewModel
        {
            DatabasePath = database.Path
        };
        await viewModel.RefreshAsync();
        viewModel.SelectedBackup = viewModel.Backups.Single(item => item.Id == backup.Id);
        await WaitForPreflightAsync(viewModel);

        Assert.True(viewModel.SelectedBackupCanRestore);
        Assert.False(viewModel.RestoreSelectedBackupCommand.CanExecute(null));

        viewModel.RestoreConfirmed = true;
        Assert.True(viewModel.RestoreSelectedBackupCommand.CanExecute(null));
        await viewModel.RestoreSelectedBackupAsync();

        database.Context.ChangeTracker.Clear();
        Assert.Equal("Đã phục hồi database từ backup.", viewModel.StatusMessage);
        Assert.Equal("ORIGINAL", database.Context.QuanNhan.Single().FullName);
    }

    private static async Task WaitForPreflightAsync(MainWindowViewModel viewModel)
    {
        for (var i = 0; i < 50 && viewModel.RestorePreflightStatus == "Đang kiểm tra backup..."; i++)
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
}
