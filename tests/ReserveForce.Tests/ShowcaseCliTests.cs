using ReserveForce.Data;
using ReserveForce.Import;
using ReserveForce.Template;
using Microsoft.EntityFrameworkCore;

namespace ReserveForce.Tests;

public sealed class ShowcaseCliTests
{
    private static readonly string WorkbookPath = OfficialWorkbookFixture.GetPath();
    private const string TestPassphrase = "cli-test-passphrase";

    [Fact]
    public async Task DatabaseCommandsRequirePassphrase()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        var originalError = Console.Error;
        await using var writer = new StringWriter();
        Console.SetError(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync(["status", "--database", databasePath]);

            Assert.Equal(2, exitCode);
            Assert.Contains("--passphrase", writer.ToString());
            Assert.False(File.Exists(databasePath));
        }
        finally
        {
            Console.SetError(originalError);
            DeleteSqliteFiles(databasePath);
        }
    }

    [Fact]
    public async Task StatusPrintsExistingDatabaseSummary()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.ImportBatches.Add(new ImportBatch
        {
            SourceType = "OFFICIAL_TEMPLATE",
            Status = "IMPORTED",
            SuccessRows = 1,
            StartedAt = DateTimeOffset.UtcNow
        });
        database.Context.AuditLogs.Add(new AuditLog
        {
            Action = "RESTORE_COMPLETED",
            EntityType = "import_backup",
            EntityId = "backup-id",
            Summary = "Restored database from backup demo.rfbackup."
        });
        await database.Context.SaveChangesAsync();

        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync(["status", "--database", database.Path, "--passphrase", TestPassphrase]);

            Assert.Equal(0, exitCode);
            Assert.Contains("Tổng quan MVP", writer.ToString());
            Assert.Contains("Lô mới nhất: IMPORTED", writer.ToString());
            Assert.Contains("Phục hồi mới nhất: Restored database from backup demo.rfbackup.", writer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task BackupCommandCreatesManualBackup()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "backup",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--backup-dir", backupDirectory
            ]);

            Assert.Equal(0, exitCode);
            Assert.Contains("Đã tạo backup thủ công.", writer.ToString());
            var backup = Assert.Single(database.Context.ImportBackups);
            Assert.Equal("MANUAL", backup.BackupType);
            Assert.True(File.Exists(backup.BackupPath));
        }
        finally
        {
            Console.SetOut(originalOut);
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task BackupsCommandPrintsIntegrityStatus()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var originalOut = Console.Out;

        try
        {
            await ShowcaseCli.RunAsync([
                "backup",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--backup-dir", backupDirectory
            ]);

            await using var okWriter = new StringWriter();
            Console.SetOut(okWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync(["backups", "--database", database.Path, "--passphrase", TestPassphrase]));
            Assert.Contains(" | OK", okWriter.ToString());

            var backup = database.Context.ImportBackups.Single();
            await File.AppendAllTextAsync(backup.BackupPath, "changed");
            await using var mismatchWriter = new StringWriter();
            Console.SetOut(mismatchWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync(["backups", "--database", database.Path, "--passphrase", TestPassphrase]));
            Assert.Contains(" | HASH_MISMATCH", mismatchWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task PassphraseOptionCreatesEncryptedDatabaseWithoutPrintingPassphrase()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        const string passphrase = "cli-passphrase";
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "person-create",
                "--database", databasePath,
                "--passphrase", passphrase,
                "--name", "CLI ENCRYPTED"
            ]);

            Assert.Equal(0, exitCode);
            Assert.DoesNotContain(passphrase, writer.ToString());
            await AssertCannotOpenAsync(databasePath, null);
            await AssertCannotOpenAsync(databasePath, "wrong-passphrase");
            await using var context = new ReserveForceDbContext(
                ReserveForceDbContextOptions.CreateSqlite(databasePath, passphrase));
            Assert.Equal("CLI ENCRYPTED", (await context.QuanNhan.SingleAsync()).FullName);
        }
        finally
        {
            Console.SetOut(originalOut);
            DeleteSqliteFiles(databasePath);
        }
    }

    [OfficialWorkbookFact]
    public async Task FakeWorkbookCommandWritesOfficialTemplateCopy()
    {
        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "fake-workbook",
                "--template", WorkbookPath,
                "--output", outputPath
            ]);

            Assert.Equal(0, exitCode);
            Assert.Contains("Đã tạo workbook fake cho pilot.", writer.ToString());
            Assert.True(OfficialTemplateDetector.IsOfficialTemplate(outputPath));
        }
        finally
        {
            Console.SetOut(originalOut);
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task PeopleCommandPrintsFirstFiftyWithMaskedCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        for (var i = 0; i < 51; i++)
        {
            database.Context.QuanNhan.Add(new QuanNhan
            {
                FullName = $"PERSON {i:00}",
                FullNameNormalized = $"PERSON {i:00}",
                CitizenIdNormalized = $"12345678{i:0000}",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddDays(i)
            });
        }
        await database.Context.SaveChangesAsync();
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync(["people", "--database", database.Path, "--passphrase", TestPassphrase]);
            var output = writer.ToString();

            Assert.Equal(0, exitCode);
            Assert.Contains("Danh sách quân nhân", output);
            Assert.Contains("PERSON 00 | ****0000 |", output);
            Assert.DoesNotContain("123456780000", output);
            Assert.DoesNotContain("PERSON 50", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task PeopleCommandSearchesByNameOrLastFourCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("ALPHA PERSON", "123456780001"));
        database.Context.QuanNhan.Add(Person("BRAVO PERSON", "123456789999"));
        await database.Context.SaveChangesAsync();
        var originalOut = Console.Out;

        try
        {
            await using var nameWriter = new StringWriter();
            Console.SetOut(nameWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync(["people", "--database", database.Path, "--passphrase", TestPassphrase, "--search", "alpha"]));
            Assert.Contains("ALPHA PERSON | ****0001 |", nameWriter.ToString());
            Assert.DoesNotContain("BRAVO PERSON", nameWriter.ToString());

            await using var lastFourWriter = new StringWriter();
            Console.SetOut(lastFourWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync(["people", "--database", database.Path, "--passphrase", TestPassphrase, "--search", "9999"]));
            Assert.Contains("BRAVO PERSON | ****9999 |", lastFourWriter.ToString());
            Assert.DoesNotContain("123456789999", lastFourWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task PeopleCommandLimitsResults()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.QuanNhan.Add(Person("ALPHA ONE", "123456780001"));
        database.Context.QuanNhan.Add(Person("ALPHA TWO", "123456780002"));
        database.Context.QuanNhan.Add(Person("BRAVO PERSON", "123456789999"));
        await database.Context.SaveChangesAsync();
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "people",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--search", "alpha",
                "--limit", "1"
            ]);
            var output = writer.ToString();

            Assert.Equal(0, exitCode);
            Assert.Contains("Hiển thị 1 hồ sơ.", output);
            Assert.Contains("ALPHA ONE | ****0001 |", output);
            Assert.DoesNotContain("ALPHA TWO", output);
            Assert.DoesNotContain("123456780001", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task PeopleCommandRejectsInvalidLimit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var originalError = Console.Error;
        await using var writer = new StringWriter();
        Console.SetError(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "people",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--limit", "51"
            ]);

            Assert.Equal(2, exitCode);
            Assert.Contains("--limit", writer.ToString());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    [Fact]
    public async Task PeopleCommandPrintsEmptyMessageWhenNoRowsMatch()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            Assert.Equal(0, await ShowcaseCli.RunAsync(["people", "--database", database.Path, "--passphrase", TestPassphrase, "--search", "missing"]));

            Assert.Contains("Danh sách quân nhân", writer.ToString());
            Assert.Contains("Không có hồ sơ phù hợp.", writer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task CommitImportRequiresExplicitConfirm()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        database.Context.ImportBatches.Add(new ImportBatch
        {
            SourceType = "OFFICIAL_TEMPLATE",
            Status = "PENDING"
        });
        await database.Context.SaveChangesAsync();
        var batch = database.Context.ImportBatches.Single();
        var originalError = Console.Error;
        await using var writer = new StringWriter();
        Console.SetError(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "commit",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--batch-id", batch.Id
            ]);

            Assert.Equal(2, exitCode);
            Assert.Contains("--confirm", writer.ToString());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    [OfficialWorkbookFact]
    public async Task ReviewOnlyImportCanBeCommittedAfterConfirmation()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var originalOut = Console.Out;

        try
        {
            await using var reviewWriter = new StringWriter();
            Console.SetOut(reviewWriter);
            var reviewExitCode = await ShowcaseCli.RunAsync([
                "import",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--backup-dir", backupDirectory,
                "--workbook", WorkbookPath,
                "--review-only"
            ]);

            var batch = database.Context.ImportBatches.Single();
            Assert.Equal(0, reviewExitCode);
            Assert.Contains("Chưa commit dữ liệu", reviewWriter.ToString());
            Assert.Equal("PENDING", batch.Status);
            Assert.Equal(0, database.Context.QuanNhan.Count());
            Assert.Equal(0, database.Context.ImportBackups.Count());

            await using var commitWriter = new StringWriter();
            Console.SetOut(commitWriter);
            var commitExitCode = await ShowcaseCli.RunAsync([
                "commit",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--backup-dir", backupDirectory,
                "--batch-id", batch.Id,
                "--confirm"
            ]);

            database.Context.ChangeTracker.Clear();
            Assert.Equal(0, commitExitCode);
            Assert.Contains("Đã commit lô import đã rà soát.", commitWriter.ToString());
            Assert.Equal("IMPORTED", database.Context.ImportBatches.Single().Status);
            Assert.Equal(285, database.Context.QuanNhan.Count());
            Assert.Equal("BEFORE_IMPORT", database.Context.ImportBackups.Single().BackupType);
        }
        finally
        {
            Console.SetOut(originalOut);
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task ResolveConflictCommandSetsAction()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var conflict = new ImportConflict
        {
            ImportBatchId = "batch-id",
            ImportRowId = "row-id",
            ExistingQuanNhanId = "person-id",
            ConflictType = "CITIZEN_ID_EXISTS",
            Status = "PENDING"
        };
        database.Context.ImportConflicts.Add(conflict);
        await database.Context.SaveChangesAsync();
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "resolve-conflict",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--conflict-id", conflict.Id,
                "--action", "UPDATE_FROM_IMPORT"
            ]);

            database.Context.ChangeTracker.Clear();
            var resolved = database.Context.ImportConflicts.Single();
            Assert.Equal(0, exitCode);
            Assert.Contains("UPDATE_FROM_IMPORT", writer.ToString());
            Assert.Equal("RESOLVED", resolved.Status);
            Assert.Equal("UPDATE_FROM_IMPORT", resolved.ResolvedAction);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task PersonCrudCommandsCreateUpdateSoftDeleteAndRestore()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var originalOut = Console.Out;

        try
        {
            await using var createWriter = new StringWriter();
            Console.SetOut(createWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync([
                "person-create",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--name", "ALPHA PERSON",
                "--citizen-id", "123456780001"
            ]));
            var id = createWriter.ToString()
                .Split(Environment.NewLine)
                .Single(line => line.StartsWith("ID:", StringComparison.Ordinal))
                .Replace("ID:", string.Empty, StringComparison.Ordinal)
                .Trim();

            Assert.Equal(0, await ShowcaseCli.RunAsync([
                "person-update",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--id", id,
                "--name", "BRAVO PERSON",
                "--citizen-id", "123456780001"
            ]));
            Assert.Equal(0, await ShowcaseCli.RunAsync(["person-delete", "--database", database.Path, "--passphrase", TestPassphrase, "--id", id]));
            database.Context.ChangeTracker.Clear();
            Assert.NotNull(database.Context.QuanNhan.Single().DeletedAt);

            Assert.Equal(0, await ShowcaseCli.RunAsync(["person-restore", "--database", database.Path, "--passphrase", TestPassphrase, "--id", id]));
            database.Context.ChangeTracker.Clear();
            Assert.Null(database.Context.QuanNhan.Single().DeletedAt);
            Assert.Equal("BRAVO PERSON", database.Context.QuanNhan.Single().FullName);
            Assert.Equal(4, database.Context.AuditLogs.Count());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task RestoreCommandRequiresExplicitConfirm()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var originalError = Console.Error;
        await using var writer = new StringWriter();
        Console.SetError(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "restore",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--backup-id", "backup-id"
            ]);

            Assert.Equal(2, exitCode);
            Assert.Contains("--confirm", writer.ToString());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    [Fact]
    public async Task RestoreCommandRestoresWhenConfirmed()
    {
        await using var database = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        database.Context.QuanNhan.Add(Person("ORIGINAL"));
        await database.Context.SaveChangesAsync();
        await ShowcaseCli.RunAsync(["backup", "--database", database.Path, "--passphrase", TestPassphrase, "--backup-dir", backupDirectory]);
        var backup = database.Context.ImportBackups.Single();

        database.Context.QuanNhan.RemoveRange(database.Context.QuanNhan);
        database.Context.QuanNhan.Add(Person("CHANGED"));
        await database.Context.SaveChangesAsync();
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "restore",
                "--database", database.Path, "--passphrase", TestPassphrase,
                "--backup-dir", backupDirectory,
                "--backup-id", backup.Id,
                "--confirm"
            ]);

            database.Context.ChangeTracker.Clear();
            Assert.Equal(0, exitCode);
            Assert.Contains("Đã phục hồi database từ backup.", writer.ToString());
            Assert.Equal("ORIGINAL", database.Context.QuanNhan.Single().FullName);
        }
        finally
        {
            Console.SetOut(originalOut);
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task RestoreCommandRestoresExternalBackupFileWhenConfirmed()
    {
        await using var current = await SqliteTestDatabase.CreateAsync(TestPassphrase);
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.rfbackup");
        current.Context.QuanNhan.Add(Person("ORIGINAL", "123456789012"));
        await current.Context.SaveChangesAsync();
        await using (var source = new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(sourcePath, TestPassphrase)))
        {
            await new DatabaseSchemaMigrator(source).MigrateAsync();
            source.QuanNhan.Add(Person("RESTORED", "210987654321"));
            await source.SaveChangesAsync();
        }

        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "restore",
                "--database", current.Path,
                "--passphrase", TestPassphrase,
                "--backup-dir", backupDirectory,
                "--backup-file", sourcePath,
                "--confirm"
            ]);

            current.Context.ChangeTracker.Clear();
            var output = writer.ToString();
            Assert.Equal(0, exitCode);
            Assert.Contains("Đã phục hồi database từ backup.", output);
            Assert.DoesNotContain("210987654321", output);
            Assert.DoesNotContain(TestPassphrase, output);
            Assert.Equal("RESTORED", current.Context.QuanNhan.Single().FullName);
            Assert.Equal("EXTERNAL", current.Context.ImportBackups.Single(item => item.BackupPath == sourcePath).BackupType);
            Assert.Contains(current.Context.ImportBackups, item => item.BackupType == "BEFORE_RESTORE");
        }
        finally
        {
            Console.SetOut(originalOut);
            File.Delete(sourcePath);
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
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
}
