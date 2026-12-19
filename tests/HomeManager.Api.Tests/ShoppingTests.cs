using System.Net;
using System.Net.Http.Json;

namespace HomeManager.Api.Tests;

public sealed class ShoppingTests : ApiTestBase
{
    [Fact]
    public async Task Create_shopping_item_returns_its_fields()
    {
        using var client = CreateClient();
        await RegisterAsync(client, "Alice");
        var house = await CreateHouseAsync(client);

        var item = await CreateShoppingItemAsync(client, house.Id, "Latte", "2 litri");

        Assert.Equal("Latte", item.Name);
        Assert.Equal("2 litri", item.Quantity);
        Assert.False(item.IsPurchased);
    }

    [Fact]
    public async Task Blank_item_name_is_rejected()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/houses/{house.Id}/shopping-items",
            new { name = "   " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadAsync<ValidationProblemDto>(response);

        Assert.Contains(body.Errors.Values.SelectMany(messages => messages), message => message == "required");
    }

    [Fact]
    public async Task Toggle_changes_purchased_state_and_list_orders_active_first()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var first = await CreateShoppingItemAsync(client, house.Id, "Pane");
        await CreateShoppingItemAsync(client, house.Id, "Latte");

        var toggled = await ToggleShoppingItemAsync(client, house.Id, first.Id);

        Assert.True(toggled.IsPurchased);

        var items = await ListShoppingItemsAsync(client, house.Id);

        Assert.Equal(["Latte", "Pane"], items.Select(item => item.Name));
        Assert.False(items[0].IsPurchased);
        Assert.True(items[1].IsPurchased);

        var restored = await ToggleShoppingItemAsync(client, house.Id, first.Id);

        Assert.False(restored.IsPurchased);
    }

    [Fact]
    public async Task Any_member_can_manage_the_shared_shopping_list()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");
        var house = await CreateHouseAsync(owner);
        var invitation = await CreateInvitationAsync(owner, house.Id);

        using var partner = CreateClient();
        await RegisterAsync(partner, "Bob");
        await JoinHouseAsync(partner, invitation.Code);

        var bread = await CreateShoppingItemAsync(owner, house.Id, "Pane");
        var milk = await CreateShoppingItemAsync(partner, house.Id, "Latte");

        var partnerList = await ListShoppingItemsAsync(partner, house.Id);

        Assert.Equal(["Pane", "Latte"], partnerList.Select(item => item.Name));

        await ToggleShoppingItemAsync(partner, house.Id, bread.Id);

        var ownerList = await ListShoppingItemsAsync(owner, house.Id);

        Assert.True(ownerList.Single(item => item.Id == bread.Id).IsPurchased);

        var deleteResponse = await owner.DeleteAsync($"/api/houses/{house.Id}/shopping-items/{milk.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Single(await ListShoppingItemsAsync(partner, house.Id));
    }

    [Fact]
    public async Task Clear_purchased_removes_only_purchased_items()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);

        var bought = await CreateShoppingItemAsync(client, house.Id, "Pane");
        await CreateShoppingItemAsync(client, house.Id, "Latte");
        await ToggleShoppingItemAsync(client, house.Id, bought.Id);

        var response = await client.DeleteAsync($"/api/houses/{house.Id}/shopping-items/purchased");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Latte"], (await ListShoppingItemsAsync(client, house.Id)).Select(item => item.Name));
    }

    [Fact]
    public async Task Delete_removes_the_item()
    {
        using var client = CreateClient();
        await RegisterAsync(client);
        var house = await CreateHouseAsync(client);
        var item = await CreateShoppingItemAsync(client, house.Id, "Detersivo");

        var response = await client.DeleteAsync($"/api/houses/{house.Id}/shopping-items/{item.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await ListShoppingItemsAsync(client, house.Id));
    }

    [Fact]
    public async Task Outsider_cannot_access_the_shopping_list()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");
        var house = await CreateHouseAsync(owner);
        var item = await CreateShoppingItemAsync(owner, house.Id, "Pane");

        using var outsider = CreateClient();
        await RegisterAsync(outsider, "Eve");

        var listResponse = await outsider.GetAsync($"/api/houses/{house.Id}/shopping-items");
        var createResponse = await outsider.PostAsJsonAsync(
            $"/api/houses/{house.Id}/shopping-items",
            new { name = "Latte" });
        var toggleResponse = await outsider.PostAsync(
            $"/api/houses/{house.Id}/shopping-items/{item.Id}/toggle",
            null);
        var deleteResponse = await outsider.DeleteAsync(
            $"/api/houses/{house.Id}/shopping-items/{item.Id}");

        Assert.Equal(HttpStatusCode.NotFound, listResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, toggleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
    }
}
