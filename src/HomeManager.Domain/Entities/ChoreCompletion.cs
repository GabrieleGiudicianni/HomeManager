namespace HomeManager.Domain.Entities;

/// <summary>
/// Record of a chore being completed, used for history and future statistics.
/// </summary>
public sealed class ChoreCompletion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ChoreId { get; set; }

    public Chore? Chore { get; set; }

    public Guid CompletedByUserId { get; set; }

    public DateTimeOffset CompletedAt { get; set; } = DateTimeOffset.UtcNow;
}
