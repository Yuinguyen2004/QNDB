using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

var exitCode = await ShowcaseCli.RunAsync(args);
return exitCode;

public static class ShowcaseCli
{
    public static async Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help")
        {
            PrintHelp();
            return 0;
        }

        var command = args[0];
        var options = ParseOptions(args.Skip(1));
        var databasePath = options.GetValueOrDefault("--database", "data/qndb-showcase.db");

        await using var dbContext = CreateDbContext(databasePath);
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        switch (command)
        {
            case "import":
                return await ImportAsync(dbContext, options, databasePath, cancellationToken);
            case "status":
                await PrintStatusAsync(dbContext, databasePath, cancellationToken);
                return 0;
            case "people":
                return await PrintPeopleAsync(dbContext, options, cancellationToken);
            case "backups":
                await PrintBackupsAsync(dbContext, cancellationToken);
                return 0;
            case "backup":
                return await BackupAsync(dbContext, options, databasePath, cancellationToken);
            case "restore":
                return await RestoreAsync(dbContext, options, databasePath, cancellationToken);
            case "export":
                return await ExportAsync(dbContext, options, cancellationToken);
            default:
                Console.Error.WriteLine($"Lệnh không hợp lệ: {command}");
                PrintHelp();
                return 2;
        }
    }

    private static async Task<int> BackupAsync(
        ReserveForceDbContext dbContext,
        IReadOnlyDictionary<string, string> options,
        string databasePath,
        CancellationToken cancellationToken)
    {
        var backupDirectory = options.GetValueOrDefault("--backup-dir", Path.Combine(Path.GetDirectoryName(databasePath)!, "backups"));
        var backup = await new ManualBackupService(dbContext, backupDirectory).CreateAsync(cancellationToken);

        Console.WriteLine("Đã tạo backup thủ công.");
        Console.WriteLine($"Backup: {backup.BackupFileName}");
        Console.WriteLine($"Backup ID: {backup.Id}");
        return 0;
    }

    private static async Task<int> RestoreAsync(
        ReserveForceDbContext dbContext,
        IReadOnlyDictionary<string, string> options,
        string databasePath,
        CancellationToken cancellationToken)
    {
        if (!options.TryGetValue("--backup-id", out var backupId) || string.IsNullOrWhiteSpace(backupId))
        {
            Console.Error.WriteLine("Thiếu --backup-id <id-backup>.");
            return 2;
        }

        if (!options.ContainsKey("--confirm"))
        {
            Console.Error.WriteLine("Restore cần --confirm để xác nhận thao tác ghi đè database.");
            return 2;
        }

        var backupDirectory = options.GetValueOrDefault("--backup-dir", Path.Combine(Path.GetDirectoryName(databasePath)!, "backups"));
        var result = await new BackupRestoreService(dbContext, backupDirectory).RestoreAsync(backupId, cancellationToken);
        if (!result.Restored)
        {
            Console.Error.WriteLine($"Không thể phục hồi: {result.Status}");
            return 1;
        }

        Console.WriteLine("Đã phục hồi database từ backup.");
        Console.WriteLine($"Before-restore backup ID: {result.BeforeRestoreBackupId}");
        return 0;
    }

    private static async Task<int> ExportAsync(
        ReserveForceDbContext dbContext,
        IReadOnlyDictionary<string, string> options,
        CancellationToken cancellationToken)
    {
        if (!options.TryGetValue("--template", out var templatePath) || string.IsNullOrWhiteSpace(templatePath))
        {
            Console.Error.WriteLine("Thiếu --template <file-template.xlsx>.");
            return 2;
        }

        if (!options.TryGetValue("--output", out var outputPath) || string.IsNullOrWhiteSpace(outputPath))
        {
            Console.Error.WriteLine("Thiếu --output <file-xuat.xlsx>.");
            return 2;
        }

        var count = await new OfficialTemplateExporter(dbContext)
            .ExportAsync(templatePath, outputPath, overwrite: true, cancellationToken);

        Console.WriteLine($"Đã xuất {count} hồ sơ vào template chính thức.");
        Console.WriteLine($"File xuất: {outputPath}");
        return 0;
    }

    private static async Task<int> ImportAsync(
        ReserveForceDbContext dbContext,
        IReadOnlyDictionary<string, string> options,
        string databasePath,
        CancellationToken cancellationToken)
    {
        if (!options.TryGetValue("--workbook", out var workbookPath) || string.IsNullOrWhiteSpace(workbookPath))
        {
            Console.Error.WriteLine("Thiếu --workbook <đường-dẫn-file-xlsx>.");
            return 2;
        }

        if (!File.Exists(workbookPath))
        {
            Console.Error.WriteLine($"Không tìm thấy file Excel: {workbookPath}");
            return 2;
        }

        var backupDirectory = options.GetValueOrDefault("--backup-dir", Path.Combine(Path.GetDirectoryName(databasePath)!, "backups"));
        var batch = await new OfficialTemplateImportPipeline(dbContext, backupDirectory)
            .RunAsync(workbookPath, cancellationToken);

        Console.WriteLine("Nhập template chính thức hoàn tất.");
        await PrintBatchAsync(dbContext, batch.Id, cancellationToken);
        await PrintStatusAsync(dbContext, databasePath, cancellationToken);
        return 0;
    }

    private static ReserveForceDbContext CreateDbContext(string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        var options = new DbContextOptionsBuilder<ReserveForceDbContext>()
            .UseSqlite($"Data Source={databasePath}")
            .Options;
        return new ReserveForceDbContext(options);
    }

    private static async Task PrintBatchAsync(
        ReserveForceDbContext dbContext,
        string batchId,
        CancellationToken cancellationToken)
    {
        var batch = await dbContext.ImportBatches.SingleAsync(item => item.Id == batchId, cancellationToken);

        Console.WriteLine($"Lô import: {batch.Id}");
        Console.WriteLine($"Trạng thái: {batch.Status}");
        Console.WriteLine($"Dòng đã đọc: {batch.TotalRows}");
        Console.WriteLine($"Tạo hồ sơ: {batch.SuccessRows}");
        Console.WriteLine($"Bỏ qua: {batch.SkippedRows}");
        Console.WriteLine($"Cảnh báo: {batch.WarningRows}");
        Console.WriteLine($"Lỗi: {batch.ErrorRows}");
        Console.WriteLine($"Xung đột: {batch.ConflictRows}");
    }

    private static async Task PrintStatusAsync(
        ReserveForceDbContext dbContext,
        string databasePath,
        CancellationToken cancellationToken)
    {
        var latestBatch = (await dbContext.ImportBatches.ToListAsync(cancellationToken))
            .OrderByDescending(batch => batch.StartedAt)
            .FirstOrDefault();
        var latestBackup = (await new BackupHistoryQuery(dbContext)
            .ListNewestFirstAsync(limit: 1, cancellationToken: cancellationToken))
            .FirstOrDefault();
        var latestRestore = (await dbContext.AuditLogs
            .Where(item => item.Action == "RESTORE_COMPLETED")
            .ToListAsync(cancellationToken))
            .OrderByDescending(item => item.CreatedAt)
            .FirstOrDefault();

        Console.WriteLine("Tổng quan MVP");
        Console.WriteLine($"Database: {databasePath}");
        Console.WriteLine($"Hồ sơ quân nhân: {await dbContext.QuanNhan.CountAsync(cancellationToken)}");
        Console.WriteLine($"Lô import: {await dbContext.ImportBatches.CountAsync(cancellationToken)}");
        Console.WriteLine($"Backup: {await dbContext.ImportBackups.CountAsync(cancellationToken)}");
        Console.WriteLine($"Nhật ký: {await dbContext.AuditLogs.CountAsync(cancellationToken)}");

        if (latestBatch is not null)
        {
            Console.WriteLine($"Lô mới nhất: {latestBatch.Status}, tạo {latestBatch.SuccessRows}, bỏ qua {latestBatch.SkippedRows}");
        }

        if (latestBackup is not null)
        {
            Console.WriteLine($"Backup mới nhất: {latestBackup.BackupType} - {latestBackup.BackupFileName}");
        }

        if (latestRestore is not null)
        {
            Console.WriteLine($"Phục hồi mới nhất: {latestRestore.Summary}");
        }
    }

    private static async Task PrintBackupsAsync(
        ReserveForceDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var backups = await new BackupHistoryQuery(dbContext).ListNewestFirstAsync(cancellationToken: cancellationToken);
        var verifier = new BackupIntegrityVerifier(dbContext);

        Console.WriteLine("Danh sách backup");
        foreach (var backup in backups)
        {
            var integrity = await verifier.CheckAsync(backup.Id, cancellationToken);
            Console.WriteLine($"{backup.CreatedAt:yyyy-MM-dd HH:mm:ss} | {backup.BackupType} | {backup.BackupFileName} | {backup.Id} | {integrity.Status}");
        }
    }

    private static async Task<int> PrintPeopleAsync(
        ReserveForceDbContext dbContext,
        IReadOnlyDictionary<string, string> options,
        CancellationToken cancellationToken)
    {
        var limit = 50;
        if (options.TryGetValue("--limit", out var rawLimit) &&
            (!int.TryParse(rawLimit, out limit) || limit is < 1 or > 50))
        {
            Console.Error.WriteLine("--limit phải là số từ 1 đến 50.");
            return 2;
        }

        Console.WriteLine("Danh sách quân nhân");
        var people = await new PersonnelListQuery(dbContext)
            .ListFirstAsync(limit, options.GetValueOrDefault("--search"), cancellationToken);
        if (people.Count == 0)
        {
            Console.WriteLine("Không có hồ sơ phù hợp.");
            return 0;
        }

        Console.WriteLine($"Hiển thị {people.Count} hồ sơ.");
        foreach (var person in people)
        {
            Console.WriteLine($"{person.FullName} | {person.MaskedCitizenId} | {person.CreatedAt}");
        }

        return 0;
    }

    private static Dictionary<string, string> ParseOptions(IEnumerable<string> args)
    {
        var result = new Dictionary<string, string>();
        string? pendingKey = null;

        foreach (var arg in args)
        {
            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                pendingKey = arg;
                result[pendingKey] = string.Empty;
                continue;
            }

            if (pendingKey is not null)
            {
                result[pendingKey] = arg;
                pendingKey = null;
            }
        }

        return result;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("Quản lý Quân nhân Dự bị - MVP");
        Console.WriteLine("Lệnh:");
        Console.WriteLine("  import --workbook <file.xlsx> [--database data/qndb-showcase.db] [--backup-dir data/backups]");
        Console.WriteLine("  backup [--database data/qndb-showcase.db] [--backup-dir data/backups]");
        Console.WriteLine("  restore --backup-id <id> --confirm [--database data/qndb-showcase.db] [--backup-dir data/backups]");
        Console.WriteLine("  export --template <template.xlsx> --output <output.xlsx> [--database data/qndb-showcase.db]");
        Console.WriteLine("  people [--search <text-or-last4>] [--limit <1-50>] [--database data/qndb-showcase.db]");
        Console.WriteLine("  status [--database data/qndb-showcase.db]");
        Console.WriteLine("  backups [--database data/qndb-showcase.db]");
    }
}
