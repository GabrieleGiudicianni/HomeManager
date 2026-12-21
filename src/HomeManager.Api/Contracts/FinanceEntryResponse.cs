using HomeManager.Domain.Entities;

namespace HomeManager.Api.Contracts;

/// <summary>
/// Finance entry projection shared by all finance endpoints.
/// </summary>
public sealed record FinanceEntryResponse(
    Guid Id,
    FinanceEntryType Type,
    decimal Amount,
    string Description,
    string Category,
    DateOnly Date,
    DateTimeOffset CreatedAt,
    string CreatedByName);
