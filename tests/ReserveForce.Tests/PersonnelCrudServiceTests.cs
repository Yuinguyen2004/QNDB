using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class PersonnelCrudServiceTests
{
    [Fact]
    public async Task CreatesUpdatesSoftDeletesAndRestoresWithAudit()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new PersonnelCrudService(database.Context);

        var created = await service.CreateAsync(" Nguyen Van A ", "079 123 456 789");
        await service.UpdateAsync(created.Id, "Nguyen Van B", "079123456789");
        await service.SoftDeleteAsync(created.Id);
        await service.RestoreAsync(created.Id);

        var person = await database.Context.QuanNhan.SingleAsync();
        Assert.Equal("Nguyen Van B", person.FullName);
        Assert.Equal("NGUYEN VAN B", person.FullNameNormalized);
        Assert.Equal("079123456789", person.CitizenIdNormalized);
        Assert.Null(person.DeletedAt);
        Assert.Equal(
            ["PERSON_CREATED", "PERSON_UPDATED", "PERSON_SOFT_DELETED", "PERSON_RESTORED"],
            (await database.Context.AuditLogs.ToListAsync()).OrderBy(log => log.CreatedAt).Select(log => log.Action));
    }

    [Fact]
    public async Task RejectsBlankNameAndInvalidCitizenId()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new PersonnelCrudService(database.Context);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync("   "));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync("Nguyen Van A", "123"));
    }

    [Fact]
    public async Task PersistsManualTemplateSourceJson()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new PersonnelCrudService(database.Context);

        var created = await service.CreateAsync("Nguyen Van A", sourceRawJson: """{"sheet1_cells":[]}""");
        await service.UpdateAsync(created.Id, "Nguyen Van A", sourceRawJson: """{"sheet1_cells":[{"value":"LDPT"}]}""");

        Assert.Equal("""{"sheet1_cells":[{"value":"LDPT"}]}""", database.Context.QuanNhan.Single().SourceRawJson);
    }

    [Fact]
    public async Task SoftDeletedPeopleAreHiddenFromList()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new PersonnelCrudService(database.Context);
        var active = await service.CreateAsync("Active Person", "123456780001");
        var deleted = await service.CreateAsync("Deleted Person", "123456780002");
        await service.SoftDeleteAsync(deleted.Id);

        var people = await new PersonnelListQuery(database.Context).ListFirstAsync();

        Assert.Contains(people, person => person.FullName == active.FullName);
        Assert.DoesNotContain(people, person => person.FullName == deleted.FullName);
    }
}
