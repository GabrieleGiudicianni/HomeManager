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
    DateOnly? DueDate,
    string Recurrence,
    string Priority,
    string Status,
    DateTimeOffset? LastCompletedAt,
    Guid? LastCompletedByUserId,
    string? LastCompletedByName,
    DateTimeOffset CreatedAt);

public sealed record AgendaItemDto(Guid HouseId, string HouseName, ChoreDto Chore);

public sealed record ShoppingItemDto(
    Guid Id,
    string Name,
    string? Quantity,
    bool IsPurchased,
    DateTimeOffset CreatedAt);

public sealed record FinanceEntryDto(
    Guid Id,
    string Type,
    decimal Amount,
    string Description,
    string Category,
    DateOnly Date,
    DateTimeOffset CreatedAt,
    string CreatedByName);

public sealed record ApiErrorDto(string Code, string Message);

public sealed record ApiValidationErrorDto(string Code, string Message, IReadOnlyList<ApiErrorDto> Errors);

public sealed record ValidationProblemDto(IReadOnlyDictionary<string, string[]> Errors);
