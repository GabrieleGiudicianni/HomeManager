using System.Net;
using System.Net.Http.Json;

namespace HomeManager.Api.Tests;

public sealed class HousesTests : ApiTestBase
{
    [Fact]
    public async Task Created_house_is_owned_by_the_caller()
    {
        using var client = CreateClient();

        await RegisterAsync(client);

        var house = await CreateHouseAsync(client, "Casa Test");

        var houses = await ReadAsync<List<HouseDto>>(await client.GetAsync("/api/houses"));

        var only = Assert.Single(houses);

        Assert.Equal(house.Id, only.Id);
        Assert.Equal("Casa Test", only.Name);
        Assert.Equal("Owner", only.Role);
    }

    [Fact]
    public async Task Invitation_code_lets_a_second_user_join()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");

        var house = await CreateHouseAsync(owner);
        var invitation = await CreateInvitationAsync(owner, house.Id);

        using var partner = CreateClient();
        await RegisterAsync(partner, "Bob");

        var joined = await JoinHouseAsync(partner, invitation.Code);

        Assert.Equal(house.Id, joined.Id);
        Assert.Equal("Member", joined.Role);

        var details = await ReadAsync<HouseDetailsDto>(
            await owner.GetAsync($"/api/houses/{house.Id}"));

        Assert.Equal(2, details.Members.Count);
        Assert.Contains(details.Members, m => m.Role == "Owner" && m.DisplayName == "Alice");
        Assert.Contains(details.Members, m => m.Role == "Member" && m.DisplayName == "Bob");
    }

    [Fact]
    public async Task Only_the_owner_can_invite()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");

        var house = await CreateHouseAsync(owner);
        var invitation = await CreateInvitationAsync(owner, house.Id);

        using var partner = CreateClient();
        await RegisterAsync(partner, "Bob");
        await JoinHouseAsync(partner, invitation.Code);

        var response = await partner.PostAsJsonAsync(
            $"/api/houses/{house.Id}/invitations",
            new { expiresInDays = 7 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Invitation_code_cannot_be_used_twice()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");

        var house = await CreateHouseAsync(owner);
        var invitation = await CreateInvitationAsync(owner, house.Id);

        using var partner = CreateClient();
        await RegisterAsync(partner, "Bob");
        await JoinHouseAsync(partner, invitation.Code);

        using var third = CreateClient();
        await RegisterAsync(third, "Eve");

        var response = await third.PostAsJsonAsync("/api/houses/join", new { code = invitation.Code });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_invitation_code_returns_404()
    {
        using var client = CreateClient();
        await RegisterAsync(client);

        var response = await client.PostAsJsonAsync("/api/houses/join", new { code = "ZZZZ9999" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Outsider_cannot_read_the_house()
    {
        using var owner = CreateClient();
        await RegisterAsync(owner, "Alice");

        var house = await CreateHouseAsync(owner);

        using var outsider = CreateClient();
        await RegisterAsync(outsider, "Eve");

        var response = await outsider.GetAsync($"/api/houses/{house.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
