using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ReserveForce.Data;

public static class ReserveForceDbContextOptions
{
    private static int sqliteInitialized;

    public static DbContextOptions<ReserveForceDbContext> CreateSqlite(
        string databasePath,
        string? passphrase = null,
        SqliteOpenMode mode = SqliteOpenMode.ReadWriteCreate)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        return new DbContextOptionsBuilder<ReserveForceDbContext>()
            .UseSqlite(CreateSqliteConnectionString(databasePath, passphrase, mode))
            .Options;
    }

    public static SqliteConnection CreateSqliteConnection(
        string databasePath,
        string? passphrase = null,
        SqliteOpenMode mode = SqliteOpenMode.ReadWriteCreate)
    {
        return new SqliteConnection(CreateSqliteConnectionString(databasePath, passphrase, mode));
    }

    public static string CreateSqliteConnectionString(
        string databasePath,
        string? passphrase = null,
        SqliteOpenMode mode = SqliteOpenMode.ReadWriteCreate)
    {
        EnsureSqliteInitialized();
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = mode
        };

        if (!string.IsNullOrEmpty(passphrase))
        {
            builder.Password = passphrase;
        }

        return builder.ToString();
    }

    public static string? PassphraseFrom(SqliteConnection connection)
    {
        var passphrase = new SqliteConnectionStringBuilder(connection.ConnectionString).Password;
        return string.IsNullOrEmpty(passphrase) ? null : passphrase;
    }

    public static void EnsureSqliteInitialized()
    {
        if (Interlocked.Exchange(ref sqliteInitialized, 1) == 0)
        {
            SQLitePCL.Batteries_V2.Init();
        }
    }
}
