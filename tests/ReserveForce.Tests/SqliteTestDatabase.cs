using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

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

    public static async Task<SqliteTestDatabase> CreateAsync()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<ReserveForceDbContext>()
            .UseSqlite($"Data Source={path}")
            .Options;
        var context = new ReserveForceDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Database.OpenConnectionAsync();

        return new SqliteTestDatabase(path, context);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        File.Delete(_path);
    }
}
