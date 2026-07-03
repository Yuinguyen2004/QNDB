using System.Data;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public sealed class DatabaseSchemaMigrator(
    ReserveForceDbContext dbContext,
    string? backupDirectory = null)
{
    public const int CurrentVersion = 3;
    private const string SchemaVersionKey = "schema_version";

    public async Task<DatabaseMigrationResult> MigrateAsync(CancellationToken cancellationToken = default)
    {
        var created = await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        await EnsureMetadataTableAsync(cancellationToken);

        var existingVersion = await ReadSchemaVersionAsync(cancellationToken);
        if (existingVersion is null)
        {
            if (!created)
            {
                var preVersionBackup = await new ManualBackupService(dbContext, backupDirectory)
                    .CreateBeforeMigrationAsync(cancellationToken);
                await AddDeletedAtColumnAsync(cancellationToken);
                await AddSourceRawJsonColumnAsync(cancellationToken);
                await WriteSchemaVersionAsync(CurrentVersion, cancellationToken);
                return new DatabaseMigrationResult(created, null, CurrentVersion, preVersionBackup.Id);
            }

            await WriteSchemaVersionAsync(CurrentVersion, cancellationToken);
            return new DatabaseMigrationResult(created, null, CurrentVersion, null);
        }

        if (existingVersion.Value >= CurrentVersion)
        {
            return new DatabaseMigrationResult(created, existingVersion, existingVersion.Value, null);
        }

        var backup = await new ManualBackupService(dbContext, backupDirectory)
            .CreateBeforeMigrationAsync(cancellationToken);
        if (existingVersion.Value < 2)
        {
            await AddDeletedAtColumnAsync(cancellationToken);
        }
        if (existingVersion.Value < 3)
        {
            await AddSourceRawJsonColumnAsync(cancellationToken);
        }

        await WriteSchemaVersionAsync(CurrentVersion, cancellationToken);
        return new DatabaseMigrationResult(created, existingVersion, CurrentVersion, backup.Id);
    }

    public async Task<int?> ReadSchemaVersionAsync(CancellationToken cancellationToken = default)
    {
        var connection = dbContext.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT value FROM schema_metadata WHERE key = $key";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "$key";
            parameter.Value = SchemaVersionKey;
            command.Parameters.Add(parameter);

            var value = await command.ExecuteScalarAsync(cancellationToken);
            return value is null || value is DBNull ? null : int.Parse((string)value);
        }
        finally
        {
            if (openedHere)
            {
                await connection.CloseAsync();
            }
        }
    }

    private async Task EnsureMetadataTableAsync(CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS schema_metadata (
                key TEXT PRIMARY KEY,
                value TEXT NOT NULL,
                updated_at TEXT NOT NULL
            )
            """,
            cancellationToken);
    }

    private async Task WriteSchemaVersionAsync(int version, CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
             INSERT INTO schema_metadata (key, value, updated_at)
             VALUES ({SchemaVersionKey}, {version.ToString()}, {DateTimeOffset.UtcNow.ToString("O")})
             ON CONFLICT(key) DO UPDATE SET
                value = excluded.value,
                updated_at = excluded.updated_at
             """,
            cancellationToken);
    }

    private async Task AddDeletedAtColumnAsync(CancellationToken cancellationToken)
    {
        var hasColumn = await dbContext.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('quan_nhan') WHERE name = 'deleted_at'")
            .SingleAsync(cancellationToken);
        if (hasColumn == 0)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "ALTER TABLE quan_nhan ADD COLUMN deleted_at TEXT",
                cancellationToken);
        }
    }

    private async Task AddSourceRawJsonColumnAsync(CancellationToken cancellationToken)
    {
        var hasColumn = await dbContext.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('quan_nhan') WHERE name = 'source_raw_json'")
            .SingleAsync(cancellationToken);
        if (hasColumn == 0)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "ALTER TABLE quan_nhan ADD COLUMN source_raw_json TEXT",
                cancellationToken);
        }
    }
}

public sealed record DatabaseMigrationResult(
    bool CreatedDatabase,
    int? PreviousVersion,
    int CurrentVersion,
    string? BeforeMigrationBackupId);
