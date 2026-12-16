namespace HomeManager.Domain.Entities;

/// <summary>
/// A household task shared by all members of a house, optionally repeated.
/// </summary>
public sealed class Chore
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid HouseId { get; set; }

    public House? House { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public DateOnly? DueDate { get; set; }

    public ChoreRecurrence Recurrence { get; set; } = ChoreRecurrence.None;

    public ChorePriority Priority { get; set; } = ChorePriority.Normal;

    public ChoreStatus Status { get; set; } = ChoreStatus.Todo;

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool IsArchived { get; set; }

    public ICollection<ChoreCompletion> Completions { get; set; } = new List<ChoreCompletion>();
}
