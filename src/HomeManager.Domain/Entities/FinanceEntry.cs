namespace HomeManager.Domain.Entities;

/// <summary>
/// A shared income or expense recorded by a member of a house.
/// </summary>
public sealed class FinanceEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid HouseId { get; set; }

    public House? House { get; set; }

    public FinanceEntryType Type { get; set; } = FinanceEntryType.Expense;

    public decimal Amount { get; set; }

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
