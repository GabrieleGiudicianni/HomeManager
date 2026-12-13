using HomeManager.Api.Contracts;
using HomeManager.Domain.Entities;
using HomeManager.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HomeManager.Api.Services;

/// <summary>
/// Builds chore responses enriched with the last completion and member names.
/// </summary>
internal static class ChoreMapper
{
    public static async Task<List<ChoreResponse>> BuildResponsesAsync(
        HomeManagerDbContext db,
        IReadOnlyCollection<Chore> chores)
    {
        if (chores.Count == 0)
        {
            return [];
        }

        var choreIds = chores.Select(c => c.Id).ToList();

        var completions = await db.ChoreCompletions
            .AsNoTracking()
            .Where(cc => choreIds.Contains(cc.ChoreId))
            .Select(cc => new { cc.ChoreId, cc.CompletedByUserId, cc.CompletedAt })
            .ToListAsync();

        // Ordering happens in memory: SQLite cannot sort DateTimeOffset values.
        var lastByChore = completions
            .GroupBy(cc => cc.ChoreId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(cc => cc.CompletedAt).First());

        var userIds = chores
            .Select(c => c.AssignedToUserId)
            .Concat(lastByChore.Values.Select(c => (Guid?)c.CompletedByUserId))
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var names = await db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName })
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);

        return chores.Select(chore =>
        {
            lastByChore.TryGetValue(chore.Id, out var last);

            return new ChoreResponse(
                chore.Id,
                chore.Title,
                chore.Notes,
                chore.AssignedToUserId,
                chore.AssignedToUserId is { } assigneeId ? names.GetValueOrDefault(assigneeId) : null,
                chore.DueDate,
                chore.Recurrence,
                last?.CompletedAt,
                last?.CompletedByUserId,
                last is null ? null : names.GetValueOrDefault(last.CompletedByUserId),
                chore.CreatedAt);
        }).ToList();
    }
}
