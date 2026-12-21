namespace HomeManager.Domain.Entities;

/// <summary>
/// A shared household that groups members, chores and events.
/// </summary>
public sealed class House
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public Guid OwnerId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<HouseMember> Members { get; set; } = new List<HouseMember>();

    public ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

    public ICollection<Chore> Chores { get; set; } = new List<Chore>();

    public ICollection<ShoppingItem> ShoppingItems { get; set; } = new List<ShoppingItem>();

    public ICollection<FinanceEntry> FinanceEntries { get; set; } = new List<FinanceEntry>();
}
