using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly string _path;

    private SqliteTestDatabase(string path, ReserveForceDbContext context)
    {
        _path = path;
        Context = context;
    }

    public ReserveForceDbContext Context { get; }
    public string Path => _path;

    public static async Task<SqliteTestDatabase> CreateAsync(string? passphrase = null)
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        var context = new ReserveForceDbContext(ReserveForceDbContextOptions.CreateSqlite(path, passphrase));
        await new DatabaseSchemaMigrator(context).MigrateAsync();
        await context.Database.OpenConnectionAsync();

        return new SqliteTestDatabase(path, context);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        File.Delete(_path);
        File.Delete($"{_path}-wal");
        File.Delete($"{_path}-shm");
    }
}
