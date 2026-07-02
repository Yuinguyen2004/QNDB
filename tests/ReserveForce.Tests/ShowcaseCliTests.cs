using ReserveForce.Data;

namespace ReserveForce.Tests;

public sealed class ShowcaseCliTests
{
    [Fact]
    public async Task StatusPrintsExistingDatabaseSummary()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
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
            var exitCode = await ShowcaseCli.RunAsync(["status", "--database", database.Path]);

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
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "backup",
                "--database", database.Path,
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
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var originalOut = Console.Out;

        try
        {
            await ShowcaseCli.RunAsync([
                "backup",
                "--database", database.Path,
                "--backup-dir", backupDirectory
            ]);

            await using var okWriter = new StringWriter();
            Console.SetOut(okWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync(["backups", "--database", database.Path]));
            Assert.Contains(" | OK", okWriter.ToString());

            var backup = database.Context.ImportBackups.Single();
            await File.AppendAllTextAsync(backup.BackupPath, "changed");
            await using var mismatchWriter = new StringWriter();
            Console.SetOut(mismatchWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync(["backups", "--database", database.Path]));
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
    public async Task PeopleCommandPrintsFirstFiftyWithMaskedCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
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
            var exitCode = await ShowcaseCli.RunAsync(["people", "--database", database.Path]);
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
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Context.QuanNhan.Add(Person("ALPHA PERSON", "123456780001"));
        database.Context.QuanNhan.Add(Person("BRAVO PERSON", "123456789999"));
        await database.Context.SaveChangesAsync();
        var originalOut = Console.Out;

        try
        {
            await using var nameWriter = new StringWriter();
            Console.SetOut(nameWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync(["people", "--database", database.Path, "--search", "alpha"]));
            Assert.Contains("ALPHA PERSON | ****0001 |", nameWriter.ToString());
            Assert.DoesNotContain("BRAVO PERSON", nameWriter.ToString());

            await using var lastFourWriter = new StringWriter();
            Console.SetOut(lastFourWriter);
            Assert.Equal(0, await ShowcaseCli.RunAsync(["people", "--database", database.Path, "--search", "9999"]));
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
        await using var database = await SqliteTestDatabase.CreateAsync();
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
                "--database", database.Path,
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
        await using var database = await SqliteTestDatabase.CreateAsync();
        var originalError = Console.Error;
        await using var writer = new StringWriter();
        Console.SetError(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "people",
                "--database", database.Path,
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
        await using var database = await SqliteTestDatabase.CreateAsync();
        var originalOut = Console.Out;
        await using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            Assert.Equal(0, await ShowcaseCli.RunAsync(["people", "--database", database.Path, "--search", "missing"]));

            Assert.Contains("Danh sách quân nhân", writer.ToString());
            Assert.Contains("Không có hồ sơ phù hợp.", writer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task RestoreCommandRequiresExplicitConfirm()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var originalError = Console.Error;
        await using var writer = new StringWriter();
        Console.SetError(writer);

        try
        {
            var exitCode = await ShowcaseCli.RunAsync([
                "restore",
                "--database", database.Path,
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
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        database.Context.QuanNhan.Add(Person("ORIGINAL"));
        await database.Context.SaveChangesAsync();
        await ShowcaseCli.RunAsync(["backup", "--database", database.Path, "--backup-dir", backupDirectory]);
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
                "--database", database.Path,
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
