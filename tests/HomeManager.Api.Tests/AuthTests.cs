using System.Net;
using System.Net.Http.Json;

namespace HomeManager.Api.Tests;

public sealed class AuthTests : ApiTestBase
{
    [Fact]
    public async Task Register_signs_the_user_in()
    {
        using var client = CreateClient();

        var user = await RegisterAsync(client, "Alice");

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var current = await ReadAsync<UserDto>(response);

        Assert.Equal(user.Id, current.Id);
        Assert.Equal("Alice", current.DisplayName);
    }

    [Fact]
    public async Task Register_rejects_a_duplicate_email()
    {
        using var client = CreateClient();

        var user = await RegisterAsync(client);

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Altro",
            email = user.Email,
            password = "Password1",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_rejects_a_wrong_password()
    {
        using var client = CreateClient();

        var user = await RegisterAsync(client);

        using var other = CreateClient();

        var response = await LoginAsync(other, user.Email, "WrongPass1");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_valid_credentials_signs_the_user_in()
    {
        using var client = CreateClient();

        var user = await RegisterAsync(client);

        using var other = CreateClient();

        var response = await LoginAsync(other, user.Email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var me = await ReadAsync<UserDto>(await other.GetAsync("/api/auth/me"));

        Assert.Equal(user.Id, me.Id);
    }

    [Fact]
    public async Task Unauthenticated_requests_get_401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/houses");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_signs_the_user_out()
    {
        using var client = CreateClient();

        await RegisterAsync(client);

        var logout = await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }
}
