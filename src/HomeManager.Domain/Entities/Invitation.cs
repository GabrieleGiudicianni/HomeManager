using System.ComponentModel.DataAnnotations.Schema;

namespace HomeManager.Domain.Entities;

/// <summary>
/// Single-use invitation to join a house. Only the hash of the code is stored.
/// </summary>
public sealed class Invitation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid HouseId { get; set; }

    public House? House { get; set; }

    public string CodeHash { get; set; } = string.Empty;

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset ExpiresAt { get; set; }

    public Guid? UsedByUserId { get; set; }

    public DateTimeOffset? UsedAt { get; set; }

    [NotMapped]
    public bool IsUsed => UsedAt is not null;
}
