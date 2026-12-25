using System.Net;
using System.Net.Http.Json;

namespace HomeManager.Api.Tests;

public sealed class FinanceTests : ApiTestBase
{
    [Fact]
    public async Task Create_finance_entry_returns_its_fields()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var entry = await CreateFinanceEntryAsync(
            client,
            house.Id,
            "Income",
            2500.50m,
            "Stipendio",
            new DateOnly(2026, 12, 1),
            "salary");

        Assert.Equal("Income", entry.Type);
        Assert.Equal(2500.50m, entry.Amount);
        Assert.Equal("Stipendio", entry.Description);
        Assert.Equal("salary", entry.Category);
        Assert.Equal(new DateOnly(2026, 12, 1), entry.Date);
        Assert.Equal("Alice", entry.CreatedByName);
    }

    [Fact]
    public async Task Amount_must_be_positive()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/houses/{house.Id}/finance-entries",
            new
            {
                type = "Expense",
                amount = 0m,
                description = "Spesa",
                category = "groceries",
                date = new DateOnly(2026, 12, 1),
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadAsync<ValidationProblemDto>(response);

        Assert.Contains(
            body.Errors.Values.SelectMany(messages => messages),
            message => message == "amount_out_of_range");
    }

    [Fact]
    public async Task Blank_description_is_rejected()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/houses/{house.Id}/finance-entries",
            new
            {
                type = "Expense",
                amount = 10m,
                description = "   ",
                category = "groceries",
                date = new DateOnly(2026, 12, 1),
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadAsync<ValidationProblemDto>(response);

        Assert.Contains(body.Errors.Values.SelectMany(messages => messages), message => message == "required");
    }

    [Fact]
    public async Task Blank_category_is_rejected()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/houses/{house.Id}/finance-entries",
            new
            {
                type = "Expense",
                amount = 10m,
                description = "Spesa",
                category = "   ",
                date = new DateOnly(2026, 12, 1),
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadAsync<ValidationProblemDto>(response);

        Assert.Contains(body.Errors.Values.SelectMany(messages => messages), message => message == "required");
    }

    [Fact]
    public async Task Date_is_required()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/houses/{house.Id}/finance-entries",
            new
            {
                type = "Expense",
                amount = 10m,
                description = "Spesa",
                category = "groceries",
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadAsync<ValidationProblemDto>(response);

        Assert.Contains(body.Errors.Values.SelectMany(messages => messages), message => message == "required");
    }

    [Fact]
    public async Task Update_changes_entry_fields_and_keeps_the_author()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);
        var entry = await CreateFinanceEntryAsync(
            client,
            house.Id,
            "Expense",
            10m,
            "Pane",
            new DateOnly(2026, 12, 1),
            "groceries");

        var updated = await UpdateFinanceEntryAsync(
            client,
            house.Id,
            entry.Id,
            "Income",
            1234.56m,
            "Rimborso",
            new DateOnly(2026, 11, 30),
            "other");

        Assert.Equal(entry.Id, updated.Id);
        Assert.Equal("Income", updated.Type);
        Assert.Equal(1234.56m, updated.Amount);
        Assert.Equal("Rimborso", updated.Description);
        Assert.Equal("other", updated.Category);
        Assert.Equal(new DateOnly(2026, 11, 30), updated.Date);
        Assert.Equal("Alice", updated.CreatedByName);
        Assert.Equal(entry.CreatedAt, updated.CreatedAt);

        var entries = await ListFinanceEntriesAsync(client, house.Id);

        Assert.Single(entries);
        Assert.Equal("Rimborso", entries[0].Description);
    }

    [Fact]
    public async Task Update_validates_amount_and_type()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);
        var entry = await CreateFinanceEntryAsync(
            client,
            house.Id,
            "Expense",
            10m,
            "Pane",
            new DateOnly(2026, 12, 1));

        var invalidAmountResponse = await client.PutAsJsonAsync(
            $"/api/houses/{house.Id}/finance-entries/{entry.Id}",
            new
            {
                type = "Expense",
                amount = 0m,
                description = "Pane",
                category = "groceries",
                date = new DateOnly(2026, 12, 1),
            });

        Assert.Equal(HttpStatusCode.BadRequest, invalidAmountResponse.StatusCode);

        var invalidAmountBody = await ReadAsync<ValidationProblemDto>(invalidAmountResponse);

        Assert.Contains(
            invalidAmountBody.Errors.Values.SelectMany(messages => messages),
            message => message == "amount_out_of_range");

        var invalidTypeResponse = await client.PutAsJsonAsync(
            $"/api/houses/{house.Id}/finance-entries/{entry.Id}",
            new
            {
                type = 99,
                amount = 10m,
                description = "Pane",
                category = "groceries",
                date = new DateOnly(2026, 12, 1),
            });

        Assert.Equal(HttpStatusCode.BadRequest, invalidTypeResponse.StatusCode);

        var error = await ReadErrorAsync(invalidTypeResponse);

        Assert.Equal("finance_type_invalid", error.Code);
    }

    [Fact]
    public async Task List_orders_entries_by_date_descending()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        await CreateFinanceEntryAsync(
            client,
            house.Id,
            "Expense",
            10m,
            "Gennaio",
            new DateOnly(2026, 1, 10));
        await CreateFinanceEntryAsync(
            client,
            house.Id,
            "Expense",
            20m,
            "Febbraio",
            new DateOnly(2026, 2, 1));
        await CreateFinanceEntryAsync(
            client,
            house.Id,
            "Expense",
            30m,
            "Gennaio tardi",
            new DateOnly(2026, 1, 20));

        var entries = await ListFinanceEntriesAsync(client, house.Id);

        Assert.Equal(
            ["Febbraio", "Gennaio tardi", "Gennaio"],
            entries.Select(entry => entry.Description));
    }

    [Fact]
    public async Task Any_member_can_manage_the_shared_finances()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");
        var house = await CreateHouseAsync(owner);
        var invitation = await CreateInvitationAsync(owner, house.Id);

        using var partner = CreateClient();
        await RegisterAsync(partner, "Bob");
        await JoinHouseAsync(partner, invitation.Code);

        var salary = await CreateFinanceEntryAsync(
            owner,
            house.Id,
            "Income",
            2500m,
            "Stipendio",
            new DateOnly(2026, 12, 1),
            "salary");
        var groceries = await CreateFinanceEntryAsync(
            partner,
            house.Id,
            "Expense",
            85.40m,
            "Spesa",
            new DateOnly(2026, 12, 2),
            "groceries");

        var partnerList = await ListFinanceEntriesAsync(partner, house.Id);

        Assert.Equal(["Spesa", "Stipendio"], partnerList.Select(entry => entry.Description));
        Assert.Equal(["Bob", "Alice"], partnerList.Select(entry => entry.CreatedByName));
        Assert.Equal(["groceries", "salary"], partnerList.Select(entry => entry.Category));

        var deleteResponse = await partner.DeleteAsync(
            $"/api/houses/{house.Id}/finance-entries/{salary.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(
            [groceries.Id],
            (await ListFinanceEntriesAsync(owner, house.Id)).Select(entry => entry.Id));
    }

    [Fact]
    public async Task Delete_removes_the_entry()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);
        var entry = await CreateFinanceEntryAsync(
            client,
            house.Id,
            "Expense",
            10m,
            "Pane",
            new DateOnly(2026, 12, 1));

        var response = await client.DeleteAsync(
            $"/api/houses/{house.Id}/finance-entries/{entry.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await ListFinanceEntriesAsync(client, house.Id));
    }

    [Fact]
    public async Task Outsider_cannot_access_the_finances()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");
        var house = await CreateHouseAsync(owner);
        var entry = await CreateFinanceEntryAsync(
            owner,
            house.Id,
            "Expense",
            10m,
            "Pane",
            new DateOnly(2026, 12, 1));

        using var outsider = CreateClient();
        await RegisterAsync(outsider, "Eve");

        var listResponse = await outsider.GetAsync($"/api/houses/{house.Id}/finance-entries");
        var createResponse = await outsider.PostAsJsonAsync(
            $"/api/houses/{house.Id}/finance-entries",
            new
            {
                type = "Expense",
                amount = 5m,
                description = "Latte",
                category = "groceries",
                date = new DateOnly(2026, 12, 2),
            });
        var updateResponse = await outsider.PutAsJsonAsync(
            $"/api/houses/{house.Id}/finance-entries/{entry.Id}",
            new
            {
                type = "Expense",
                amount = 5m,
                description = "Latte",
                category = "groceries",
                date = new DateOnly(2026, 12, 2),
            });
        var deleteResponse = await outsider.DeleteAsync(
            $"/api/houses/{house.Id}/finance-entries/{entry.Id}");

        Assert.Equal(HttpStatusCode.NotFound, listResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
    }
}
