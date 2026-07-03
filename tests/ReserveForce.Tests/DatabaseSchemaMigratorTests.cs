using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class DatabaseSchemaMigratorTests
{
    [Fact]
    public async Task NewDatabaseGetsCurrentSchemaVersionWithoutBackup()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        await using var dbContext = new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(path));
        var migrator = new DatabaseSchemaMigrator(dbContext);

        try
        {
            var result = await migrator.MigrateAsync();

            Assert.Null(result.PreviousVersion);
            Assert.Equal(DatabaseSchemaMigrator.CurrentVersion, result.CurrentVersion);
            Assert.Null(result.BeforeMigrationBackupId);
            Assert.Equal(DatabaseSchemaMigrator.CurrentVersion, await migrator.ReadSchemaVersionAsync());
            Assert.Empty(dbContext.ImportBackups);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OldDatabaseIsBackedUpBeforeSchemaVersionUpgrade()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var migrator = new DatabaseSchemaMigrator(database.Context, backupDirectory);
            await migrator.MigrateAsync();
            await SetSchemaVersionAsync(database.Context, 0);

            var result = await migrator.MigrateAsync();

            Assert.Equal(0, result.PreviousVersion);
            Assert.Equal(DatabaseSchemaMigrator.CurrentVersion, result.CurrentVersion);
            Assert.NotNull(result.BeforeMigrationBackupId);

            var backup = await database.Context.ImportBackups.SingleAsync();
            Assert.Equal("BEFORE_MIGRATION", backup.BackupType);
            Assert.StartsWith("before-migration-", backup.BackupFileName);
            Assert.True(File.Exists(backup.BackupPath));

            var audit = await database.Context.AuditLogs.SingleAsync();
            Assert.Equal("BACKUP_CREATED", audit.Action);
            Assert.Equal(backup.Id, audit.EntityId);

            await using var backupContext = new ReserveForceDbContext(
                ReserveForceDbContextOptions.CreateSqlite(backup.BackupPath));
            Assert.Equal(0, await new DatabaseSchemaMigrator(backupContext).ReadSchemaVersionAsync());
            Assert.Equal(DatabaseSchemaMigrator.CurrentVersion, await migrator.ReadSchemaVersionAsync());
        }
        finally
        {
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task VersionOneDatabaseGetsDeletedAtColumnBeforeUpgrade()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            await database.Context.Database.ExecuteSqlRawAsync("ALTER TABLE quan_nhan DROP COLUMN deleted_at");
            await new DatabaseSchemaMigrator(database.Context).MigrateAsync();
            await SetSchemaVersionAsync(database.Context, 1);

            var result = await new DatabaseSchemaMigrator(database.Context, backupDirectory).MigrateAsync();

            Assert.Equal(1, result.PreviousVersion);
            Assert.Equal(DatabaseSchemaMigrator.CurrentVersion, result.CurrentVersion);
            Assert.NotNull(result.BeforeMigrationBackupId);
            Assert.True(await HasDeletedAtColumnAsync(database.Context));
        }
        finally
        {
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task VersionTwoDatabaseGetsSourceRawJsonColumnBeforeUpgrade()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            await database.Context.Database.ExecuteSqlRawAsync("ALTER TABLE quan_nhan DROP COLUMN source_raw_json");
            await new DatabaseSchemaMigrator(database.Context).MigrateAsync();
            await SetSchemaVersionAsync(database.Context, 2);

            var result = await new DatabaseSchemaMigrator(database.Context, backupDirectory).MigrateAsync();

            Assert.Equal(2, result.PreviousVersion);
            Assert.Equal(DatabaseSchemaMigrator.CurrentVersion, result.CurrentVersion);
            Assert.NotNull(result.BeforeMigrationBackupId);
            Assert.True(await HasColumnAsync(database.Context, "source_raw_json"));
        }
        finally
        {
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task PreVersionedDatabaseRunsColumnMigrationsBeforeMarkingCurrent()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var backupDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            await database.Context.Database.ExecuteSqlRawAsync("ALTER TABLE quan_nhan DROP COLUMN deleted_at");
            await database.Context.Database.ExecuteSqlRawAsync("ALTER TABLE quan_nhan DROP COLUMN source_raw_json");
            await database.Context.Database.ExecuteSqlRawAsync("DELETE FROM schema_metadata WHERE key = 'schema_version'");

            var result = await new DatabaseSchemaMigrator(database.Context, backupDirectory).MigrateAsync();

            Assert.Null(result.PreviousVersion);
            Assert.Equal(DatabaseSchemaMigrator.CurrentVersion, result.CurrentVersion);
            Assert.NotNull(result.BeforeMigrationBackupId);
            Assert.True(await HasColumnAsync(database.Context, "deleted_at"));
            Assert.True(await HasColumnAsync(database.Context, "source_raw_json"));
            Assert.Equal(DatabaseSchemaMigrator.CurrentVersion, await new DatabaseSchemaMigrator(database.Context).ReadSchemaVersionAsync());
        }
        finally
        {
            if (Directory.Exists(backupDirectory))
            {
                Directory.Delete(backupDirectory, recursive: true);
            }
        }
    }

    private static Task<bool> HasDeletedAtColumnAsync(ReserveForceDbContext dbContext)
    {
        return HasColumnAsync(dbContext, "deleted_at");
    }

    private static async Task SetSchemaVersionAsync(ReserveForceDbContext dbContext, int version)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
             UPDATE schema_metadata
             SET value = {version.ToString()}, updated_at = {DateTimeOffset.UtcNow.ToString("O")}
             WHERE key = 'schema_version'
             """);
    }

    private static async Task<bool> HasColumnAsync(ReserveForceDbContext dbContext, string column)
    {
        var command = dbContext.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM pragma_table_info('quan_nhan') WHERE name = $column";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "$column";
        parameter.Value = column;
        command.Parameters.Add(parameter);
        return (long)(await command.ExecuteScalarAsync())! == 1;
    }
}
