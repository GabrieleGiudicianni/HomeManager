namespace HomeManager.Domain.Entities;

/// <summary>
/// A household task that can be assigned to a member and optionally repeated.
/// </summary>
public sealed class Chore
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid HouseId { get; set; }

    public House? House { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Notes { get; set; }

    /// <summary>
    /// Member responsible for the chore. When null the chore is unassigned.
    /// </summary>
    public Guid? AssignedToUserId { get; set; }

    public DateOnly? DueDate { get; set; }

    public ChoreRecurrence Recurrence { get; set; } = ChoreRecurrence.None;

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool IsArchived { get; set; }

    public ICollection<ChoreCompletion> Completions { get; set; } = new List<ChoreCompletion>();
}
