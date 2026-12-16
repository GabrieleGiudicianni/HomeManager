namespace HomeManager.Domain.Entities;

/// <summary>
/// How urgent a chore is. Every member of the house sees and handles all chores,
/// so the priority only drives ordering and highlighting.
/// </summary>
public enum ChorePriority
{
    Low = 0,
    Normal = 1,
    High = 2,
}
