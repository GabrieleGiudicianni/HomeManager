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
    public async Task Create_chore_returns_its_fields()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var chore = await CreateChoreAsync(
            client,
            house.Id,
            "Fare la lavatrice",
            Today,
            "Weekly",
            "Solo capi chiari");

        Assert.Equal("Fare la lavatrice", chore.Title);
        Assert.Equal("Solo capi chiari", chore.Notes);
        Assert.Equal(Today, chore.DueDate);
        Assert.Equal("Weekly", chore.Recurrence);
        Assert.Equal("Normal", chore.Priority);
        Assert.Equal("Todo", chore.Status);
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
        Assert.Equal("Todo", completed.Status);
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
    public async Task Any_member_can_edit_a_chore()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");
        var house = await CreateHouseAsync(owner);
        var invitation = await CreateInvitationAsync(owner, house.Id);
        var chore = await CreateChoreAsync(owner, house.Id, "Fare la lavatrice");

        using var partner = CreateClient();
        await RegisterAsync(partner, "Bob");
        await JoinHouseAsync(partner, invitation.Code);

        var updated = await UpdateChoreAsync(
            partner,
            house.Id,
            chore.Id,
            "Fare la lavatrice a 30 gradi",
            Today.AddDays(2),
            "Weekly",
            "Solo capi chiari",
            "High");

        Assert.Equal("Fare la lavatrice a 30 gradi", updated.Title);
        Assert.Equal("Solo capi chiari", updated.Notes);
        Assert.Equal(Today.AddDays(2), updated.DueDate);
        Assert.Equal("Weekly", updated.Recurrence);
        Assert.Equal("High", updated.Priority);
    }

    [Fact]
    public async Task Editing_with_a_blank_title_is_rejected()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);
        var chore = await CreateChoreAsync(client, house.Id, "Fare la lavatrice");

        var response = await client.PutAsJsonAsync(
            $"/api/houses/{house.Id}/chores/{chore.Id}",
            new { title = "   " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadAsync<ValidationProblemDto>(response);

        Assert.Contains(body.Errors.Values.SelectMany(messages => messages), message => message == "required");
    }

    [Fact]
    public async Task Outsider_cannot_edit_a_chore()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");
        var house = await CreateHouseAsync(owner);
        var chore = await CreateChoreAsync(owner, house.Id, "Fare la lavatrice");

        using var outsider = CreateClient();
        await RegisterAsync(outsider, "Eve");

        var response = await outsider.PutAsJsonAsync(
            $"/api/houses/{house.Id}/chores/{chore.Id}",
            new { title = "Modificata da un estraneo" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Status_moves_between_todo_and_in_progress()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);
        var chore = await CreateChoreAsync(client, house.Id, "Pulire il forno");

        var started = await ChangeStatusAsync(client, house.Id, chore.Id, "InProgress");

        Assert.Equal("InProgress", started.Status);

        var backToTodo = await ChangeStatusAsync(client, house.Id, chore.Id, "Todo");

        Assert.Equal("Todo", backToTodo.Status);
    }

    [Fact]
    public async Task Completing_an_in_progress_chore_clears_the_workflow_state()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);
        var chore = await CreateChoreAsync(client, house.Id, "Pulire il forno");

        await ChangeStatusAsync(client, house.Id, chore.Id, "InProgress");

        var completed = await CompleteChoreAsync(client, house.Id, chore.Id);

        Assert.Equal("Todo", completed.Status);
        Assert.NotNull(completed.LastCompletedAt);
    }

    [Fact]
    public async Task Priority_can_be_set_on_creation()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var chore = await CreateChoreAsync(client, house.Id, "Cambiare il filtro", priority: "High");

        Assert.Equal("High", chore.Priority);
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

        var body = await ReadAsync<ValidationProblemDto>(response);

        Assert.Contains(body.Errors.Values.SelectMany(messages => messages), message => message == "required");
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
