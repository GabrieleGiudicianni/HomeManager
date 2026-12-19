namespace HomeManager.Api.Contracts;

/// <summary>
/// Shopping list item projection shared by all shopping-list endpoints.
/// </summary>
public sealed record ShoppingItemResponse(
    Guid Id,
    string Name,
    string? Quantity,
    bool IsPurchased,
    DateTimeOffset CreatedAt);
