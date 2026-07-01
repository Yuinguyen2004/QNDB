using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Tests;

public sealed class QuanNhanSchemaTests
{
    [Fact]
    public void NormalizesCitizenIdToDigitsOrNull()
    {
        Assert.Equal("079123456789", QuanNhan.NormalizeCitizenId(" 079 123 456 789 "));
        Assert.Null(QuanNhan.NormalizeCitizenId(""));
        Assert.Null(QuanNhan.NormalizeCitizenId("   "));
        Assert.Null(QuanNhan.NormalizeCitizenId(null));
    }

    [Fact]
    public async Task AllowsMultipleRecordsWithoutCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        database.Context.QuanNhan.Add(NewPerson(citizenId: null));
        database.Context.QuanNhan.Add(NewPerson(citizenId: "   "));
        await database.Context.SaveChangesAsync();

        Assert.Equal(2, await database.Context.QuanNhan.CountAsync());
    }

    [Fact]
    public async Task RejectsDuplicateNormalizedCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        database.Context.QuanNhan.Add(NewPerson("079 123 456 789"));
        await database.Context.SaveChangesAsync();

        database.Context.QuanNhan.Add(NewPerson("079123456789"));
        await Assert.ThrowsAsync<DbUpdateException>(() => database.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task UsesInternalIdAsPrimaryKey()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var command = database.Context.Database.GetDbConnection().CreateCommand();
        command.CommandText = "PRAGMA table_info('quan_nhan');";

        var primaryKeyColumns = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (reader.GetInt32(5) > 0)
            {
                primaryKeyColumns.Add(reader.GetString(1));
            }
        }

        Assert.Equal(["id"], primaryKeyColumns);
    }

    [Fact]
    public async Task CreatesPartialUniqueIndexForCitizenIdWhenPresent()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var command = database.Context.Database.GetDbConnection().CreateCommand();
        command.CommandText = "select sql from sqlite_master where type = 'index' and name = 'idx_quan_nhan_citizen_id_unique_when_present';";

        var sql = (string?)await command.ExecuteScalarAsync();

        Assert.Contains("UNIQUE", sql);
        Assert.Contains("citizen_id_normalized", sql);
        Assert.Contains("WHERE citizen_id_normalized IS NOT NULL AND citizen_id_normalized <> ''", sql);
    }

    private static QuanNhan NewPerson(string? citizenId = null)
    {
        return new QuanNhan
        {
            CitizenId = citizenId,
            CitizenIdNormalized = QuanNhan.NormalizeCitizenId(citizenId),
            FullName = "Nguyen Van A",
            FullNameNormalized = "NGUYEN VAN A"
        };
    }
}
