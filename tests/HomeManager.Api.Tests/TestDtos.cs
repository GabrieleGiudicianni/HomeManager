namespace HomeManager.Api.Tests;

public sealed record UserDto(Guid Id, string DisplayName, string Email);

public sealed record HouseDto(Guid Id, string Name, string Role);

public sealed record MemberDto(Guid UserId, string DisplayName, string Role, DateTimeOffset JoinedAt);

public sealed record HouseDetailsDto(
    Guid Id,
    string Name,
    Guid OwnerId,
    DateTimeOffset CreatedAt,
    IReadOnlyList<MemberDto> Members);

public sealed record InvitationDto(string Code, DateTimeOffset ExpiresAt);

public sealed record ChoreDto(
    Guid Id,
    string Title,
    string? Notes,
    Guid? AssignedToUserId,
    string? AssignedToName,
    DateOnly? DueDate,
    string Recurrence,
    DateTimeOffset? LastCompletedAt,
    Guid? LastCompletedByUserId,
    string? LastCompletedByName,
    DateTimeOffset CreatedAt);

public sealed record AgendaItemDto(Guid HouseId, string HouseName, ChoreDto Chore);
