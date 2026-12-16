namespace HomeManager.Domain.Entities;

/// <summary>
/// Workflow state of a chore. "Completed" is not part of the enum on purpose:
/// it is derived from the completion history, which keeps who did it and when.
/// That way a recurring chore returns to the initial state by itself when its
/// due date advances, and future statistics can use the history.
/// </summary>
public enum ChoreStatus
{
    Todo = 0,
    InProgress = 1,
}
