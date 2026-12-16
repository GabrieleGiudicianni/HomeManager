using HomeManager.Domain.Entities;

namespace HomeManager.Api.Contracts;

/// <summary>
/// Chore projection shared by all chore-related endpoints.
/// </summary>
public sealed record ChoreResponse(
    Guid Id,
    string Title,
    string? Notes,
    DateOnly? DueDate,
    ChoreRecurrence Recurrence,
    ChorePriority Priority,
    ChoreStatus Status,
    DateTimeOffset? LastCompletedAt,
    Guid? LastCompletedByUserId,
    string? LastCompletedByName,
    DateTimeOffset CreatedAt);
