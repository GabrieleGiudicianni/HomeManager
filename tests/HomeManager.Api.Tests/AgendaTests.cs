using System.Net;

namespace HomeManager.Api.Tests;

public sealed class AgendaTests : ApiTestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    [Fact]
    public async Task Agenda_includes_chores_due_within_the_window()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client, "Casa Test");

        var soon = await CreateChoreAsync(client, house.Id, "Entro una settimana", dueDate: Today.AddDays(3));
        await CreateChoreAsync(client, house.Id, "Tra tre settimane", dueDate: Today.AddDays(21));

        var items = await ReadAsync<List<AgendaItemDto>>(
            await client.GetAsync("/api/agenda/chores?days=7"));

        var only = Assert.Single(items);

        Assert.Equal(soon.Id, only.Chore.Id);
        Assert.Equal(house.Id, only.HouseId);
        Assert.Equal("Casa Test", only.HouseName);
    }

    [Fact]
    public async Task Agenda_includes_overdue_chores()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        await CreateChoreAsync(client, house.Id, "In ritardo", dueDate: Today.AddDays(-3));

        var items = await ReadAsync<List<AgendaItemDto>>(
            await client.GetAsync("/api/agenda/chores?days=7"));

        Assert.Equal("In ritardo", Assert.Single(items).Chore.Title);
    }

    [Fact]
    public async Task Agenda_excludes_chores_of_other_houses()
    {
        using var alice = CreateClient();
        await RegisterAsync(alice, "Alice");
        var aliceHouse = await CreateHouseAsync(alice, "Casa Alice");
        await CreateChoreAsync(alice, aliceHouse.Id, "Faccenda di Alice", dueDate: Today);

        using var bob = CreateClient();
        await RegisterAsync(bob, "Bob");
        var bobHouse = await CreateHouseAsync(bob, "Casa Bob");
        await CreateChoreAsync(bob, bobHouse.Id, "Faccenda di Bob", dueDate: Today);

        var items = await ReadAsync<List<AgendaItemDto>>(
            await alice.GetAsync("/api/agenda/chores?days=7"));

        Assert.Equal("Faccenda di Alice", Assert.Single(items).Chore.Title);
    }

    [Fact]
    public async Task Agenda_rejects_an_invalid_window()
    {
        using var client = CreateClient();
        await RegisterAsync(client);

        var response = await client.GetAsync("/api/agenda/chores?days=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("days_out_of_range", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task Agenda_requires_authentication()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/agenda/chores?days=7");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
