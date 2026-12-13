namespace HomeManager.Domain.Entities;

/// <summary>
/// Association between a user and a house, with the user's role inside it.
/// </summary>
public sealed class HouseMember
{
    public Guid HouseId { get; set; }

    public House? House { get; set; }

    public Guid UserId { get; set; }

    public HouseRole Role { get; set; } = HouseRole.Member;

    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
}
