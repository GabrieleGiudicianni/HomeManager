namespace HomeManager.Domain.Entities;

/// <summary>
/// A product to buy, shared by all members of a house.
/// </summary>
public sealed class ShoppingItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid HouseId { get; set; }

    public House? House { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Quantity { get; set; }

    public bool IsPurchased { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
