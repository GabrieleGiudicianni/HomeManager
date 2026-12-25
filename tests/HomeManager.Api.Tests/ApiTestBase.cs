using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HomeManager.Api.Tests;

/// <summary>
/// Base class for API integration tests. Every test gets a fresh factory
/// and an empty SQLite database. Helper methods assume a happy path and
/// fail the test otherwise.
/// </summary>
public abstract class ApiTestBase : IDisposable
{
    private const string DefaultPassword = "Password1";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected ApiTestBase()
    {
        Factory = new ApiFactory();
    }

    protected ApiFactory Factory { get; }

    /// <summary>Creates a client with its own cookie container.</summary>
    protected HttpClient CreateClient() => Factory.CreateClient();

    protected static async Task<UserDto> RegisterAsync(HttpClient client, string displayName = "Alice")
    {
        var email = $"{Guid.NewGuid():N}@test.local";

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { displayName, email, password = DefaultPassword },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await ReadAsync<UserDto>(response);

        Assert.Equal(displayName, user.DisplayName);
        Assert.Equal(email, user.Email);

        return user;
    }

    protected static async Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password = DefaultPassword)
        => await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password, rememberMe = true },
            JsonOptions);

    protected static async Task<HouseDto> CreateHouseAsync(HttpClient client, string name = "Casa")
    {
        var response = await client.PostAsJsonAsync("/api/houses", new { name }, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var house = await ReadAsync<HouseDto>(response);

        Assert.Equal(name, house.Name);
        Assert.Equal("Owner", house.Role);

        return house;
    }

    protected static async Task<InvitationDto> CreateInvitationAsync(HttpClient client, Guid houseId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/houses/{houseId}/invitations",
            new { expiresInDays = 7 },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<InvitationDto>(response);
    }

    protected static async Task<HouseDto> JoinHouseAsync(HttpClient client, string code)
    {
        var response = await client.PostAsJsonAsync("/api/houses/join", new { code }, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<HouseDto>(response);
    }

    protected static async Task<ChoreDto> CreateChoreAsync(
        HttpClient client,
        Guid houseId,
        string title,
        DateOnly? dueDate = null,
        string recurrence = "None",
        string? notes = null,
        string priority = "Normal")
    {
        var response = await client.PostAsJsonAsync(
            $"/api/houses/{houseId}/chores",
            new { title, notes, dueDate, recurrence, priority },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadAsync<ChoreDto>(response);
    }

    protected static async Task<ChoreDto> UpdateChoreAsync(
        HttpClient client,
        Guid houseId,
        Guid choreId,
        string title,
        DateOnly? dueDate = null,
        string recurrence = "None",
        string? notes = null,
        string priority = "Normal")
    {
        var response = await client.PutAsJsonAsync(
            $"/api/houses/{houseId}/chores/{choreId}",
            new { title, notes, dueDate, recurrence, priority },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<ChoreDto>(response);
    }

    protected static async Task<ChoreDto> ChangeStatusAsync(
        HttpClient client,
        Guid houseId,
        Guid choreId,
        string status)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/houses/{houseId}/chores/{choreId}/status",
            new { status },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<ChoreDto>(response);
    }

    protected static async Task<ChoreDto> CompleteChoreAsync(HttpClient client, Guid houseId, Guid choreId)
    {
        var response = await client.PostAsync($"/api/houses/{houseId}/chores/{choreId}/complete", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<ChoreDto>(response);
    }

    protected static async Task<List<ChoreDto>> ListChoresAsync(HttpClient client, Guid houseId)
    {
        var response = await client.GetAsync($"/api/houses/{houseId}/chores");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<List<ChoreDto>>(response);
    }

    protected static async Task<ShoppingItemDto> CreateShoppingItemAsync(
        HttpClient client,
        Guid houseId,
        string name,
        string? quantity = null)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/houses/{houseId}/shopping-items",
            new { name, quantity },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadAsync<ShoppingItemDto>(response);
    }

    protected static async Task<ShoppingItemDto> ToggleShoppingItemAsync(
        HttpClient client,
        Guid houseId,
        Guid itemId)
    {
        var response = await client.PostAsync(
            $"/api/houses/{houseId}/shopping-items/{itemId}/toggle",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<ShoppingItemDto>(response);
    }

    protected static async Task<List<ShoppingItemDto>> ListShoppingItemsAsync(
        HttpClient client,
        Guid houseId)
    {
        var response = await client.GetAsync($"/api/houses/{houseId}/shopping-items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<List<ShoppingItemDto>>(response);
    }

    protected static async Task<FinanceEntryDto> CreateFinanceEntryAsync(
        HttpClient client,
        Guid houseId,
        string type,
        decimal amount,
        string description,
        DateOnly date,
        string category = "other")
    {
        var response = await client.PostAsJsonAsync(
            $"/api/houses/{houseId}/finance-entries",
            new { type, amount, description, category, date },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadAsync<FinanceEntryDto>(response);
    }

    protected static async Task<FinanceEntryDto> UpdateFinanceEntryAsync(
        HttpClient client,
        Guid houseId,
        Guid entryId,
        string type,
        decimal amount,
        string description,
        DateOnly date,
        string category = "other")
    {
        var response = await client.PutAsJsonAsync(
            $"/api/houses/{houseId}/finance-entries/{entryId}",
            new { type, amount, description, category, date },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<FinanceEntryDto>(response);
    }

    protected static async Task<List<FinanceEntryDto>> ListFinanceEntriesAsync(
        HttpClient client,
        Guid houseId)
    {
        var response = await client.GetAsync($"/api/houses/{houseId}/finance-entries");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<List<FinanceEntryDto>>(response);
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();

        var value = JsonSerializer.Deserialize<T>(content, JsonOptions);

        Assert.NotNull(value);

        return value!;
    }

    /// <summary>Reads an error payload and asserts it carries a stable code.</summary>
    protected static async Task<ApiErrorDto> ReadErrorAsync(HttpResponseMessage response)
    {
        var error = await ReadAsync<ApiErrorDto>(response);

        Assert.False(string.IsNullOrWhiteSpace(error.Code));

        return error;
    }

    public void Dispose()
    {
        Factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
