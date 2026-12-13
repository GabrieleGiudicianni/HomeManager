using System.Net;
using System.Net.Http.Json;
using HomeManager.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HomeManager.Api.Tests;

public sealed class ChoresTests : ApiTestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    [Fact]
    public async Task Create_chore_returns_its_assignee_and_state()
    {
        using var client = CreateClient();
        var alice = await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var chore = await CreateChoreAsync(
            client,
            house.Id,
            "Fare la lavatrice",
            alice.Id,
            Today,
            "Weekly",
            "Solo capi chiari");

        Assert.Equal("Fare la lavatrice", chore.Title);
        Assert.Equal("Solo capi chiari", chore.Notes);
        Assert.Equal(alice.Id, chore.AssignedToUserId);
        Assert.Equal("Alice", chore.AssignedToName);
        Assert.Equal(Today, chore.DueDate);
        Assert.Equal("Weekly", chore.Recurrence);
        Assert.Null(chore.LastCompletedAt);
    }

    [Fact]
    public async Task Completing_an_overdue_weekly_chore_moves_it_to_next_week()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var chore = await CreateChoreAsync(client, house.Id, "Pulire il bagno", dueDate: Today.AddDays(-1), recurrence: "Weekly");

        var completed = await CompleteChoreAsync(client, house.Id, chore.Id);

        Assert.Equal(Today.AddDays(7), completed.DueDate);
        Assert.NotNull(completed.LastCompletedAt);
        Assert.Equal("Alice", completed.LastCompletedByName);
    }

    [Fact]
    public async Task Completing_a_future_daily_chore_advances_one_day()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var chore = await CreateChoreAsync(client, house.Id, "Annaffiare le piante", dueDate: Today.AddDays(3), recurrence: "Daily");

        var completed = await CompleteChoreAsync(client, house.Id, chore.Id);

        Assert.Equal(Today.AddDays(4), completed.DueDate);
    }

    [Fact]
    public async Task Completing_a_one_off_chore_keeps_its_due_date()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var dueDate = Today.AddDays(-2);
        var chore = await CreateChoreAsync(client, house.Id, "Buttare la spazzatura", dueDate: dueDate);

        var completed = await CompleteChoreAsync(client, house.Id, chore.Id);

        Assert.Equal(dueDate, completed.DueDate);
    }

    [Fact]
    public async Task Completing_a_chore_records_the_history()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var chore = await CreateChoreAsync(client, house.Id, "Fare la spesa");

        await CompleteChoreAsync(client, house.Id, chore.Id);
        await CompleteChoreAsync(client, house.Id, chore.Id);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HomeManagerDbContext>();

        Assert.Equal(2, await db.ChoreCompletions.CountAsync(cc => cc.ChoreId == chore.Id));
    }

    [Fact]
    public async Task Assignee_must_be_a_member_of_the_house()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/houses/{house.Id}/chores",
            new { title = "Test", assignedToUserId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Empty_title_is_rejected()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/houses/{house.Id}/chores",
            new { title = "   " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Outsider_cannot_list_chores()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");
        var house = await CreateHouseAsync(owner);
        await CreateChoreAsync(owner, house.Id, "Fare la lavatrice");

        using var outsider = CreateClient();
        await RegisterAsync(outsider, "Eve");

        var response = await outsider.GetAsync($"/api/houses/{house.Id}/chores");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_removes_the_chore()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var chore = await CreateChoreAsync(client, house.Id, "Comprare il detersivo");

        var response = await client.DeleteAsync($"/api/houses/{house.Id}/chores/{chore.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await ListChoresAsync(client, house.Id));
    }

    [Fact]
    public async Task Chores_are_listed_by_due_date()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        await CreateChoreAsync(client, house.Id, "Senza scadenza");
        await CreateChoreAsync(client, house.Id, "Dopo", dueDate: Today.AddDays(5));
        await CreateChoreAsync(client, house.Id, "Prima", dueDate: Today.AddDays(1));

        var chores = await ListChoresAsync(client, house.Id);

        Assert.Equal(["Prima", "Dopo", "Senza scadenza"], chores.Select(c => c.Title));
    }
}
