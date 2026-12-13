namespace HomeManager.Domain.Entities;

/// <summary>
/// How often a chore repeats after being completed.
/// </summary>
public enum ChoreRecurrence
{
    None = 0,
    Daily = 1,
    Weekly = 2,
    Monthly = 3,
}
