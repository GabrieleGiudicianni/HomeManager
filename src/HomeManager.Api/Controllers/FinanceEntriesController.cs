using System.ComponentModel.DataAnnotations;
using HomeManager.Api.Contracts;
using HomeManager.Domain.Entities;
using HomeManager.Infrastructure;
using HomeManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeManager.Api.Controllers;

[ApiController]
[Route("api/houses/{houseId:guid}/finance-entries")]
[Authorize]
public sealed class FinanceEntriesController : ControllerBase
{
    private readonly HomeManagerDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public FinanceEntriesController(HomeManagerDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public sealed record FinanceEntryRequest(
        FinanceEntryType Type,
        [Range(typeof(decimal), "0.01", "999999999.99", ErrorMessage = "amount_out_of_range")]
        decimal Amount,
        [Required(ErrorMessage = "required"), StringLength(200, MinimumLength = 1, ErrorMessage = "length_invalid")]
        string Description,
        [Required(ErrorMessage = "required"), StringLength(50, MinimumLength = 1, ErrorMessage = "length_invalid")]
        string Category,
        [Required(ErrorMessage = "required")]
        DateOnly? Date);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FinanceEntryResponse>>> List(Guid houseId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var entries = await _db.FinanceEntries
            .AsNoTracking()
            .Where(e => e.HouseId == houseId)
            .ToListAsync();

        var userIds = entries
            .Select(e => e.CreatedByUserId)
            .Distinct()
            .ToList();

        var names = await _db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName })
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);

        // Ordering happens in memory: SQLite cannot sort DateTimeOffset values.
        var ordered = entries
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.CreatedAt)
            .Select(e => ToResponse(e, names.GetValueOrDefault(e.CreatedByUserId)))
            .ToList();

        return Ok(ordered);
    }

    [HttpGet("{entryId:guid}")]
    public async Task<ActionResult<FinanceEntryResponse>> Get(Guid houseId, Guid entryId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var entry = await _db.FinanceEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == entryId && e.HouseId == houseId);

        if (entry is null)
        {
            return NotFound();
        }

        return Ok(ToResponse(entry, await GetDisplayNameAsync(entry.CreatedByUserId)));
    }

    [HttpPost]
    public async Task<ActionResult<FinanceEntryResponse>> Create(
        Guid houseId,
        FinanceEntryRequest request)
    {
        var userId = GetUserId();

        if (!await IsMemberAsync(houseId, userId))
        {
            return NotFound();
        }

        if (!Enum.IsDefined(request.Type))
        {
            return BadRequest(new ApiError("finance_type_invalid", "Finance entry type is invalid."));
        }

        var entry = new FinanceEntry
        {
            HouseId = houseId,
            Type = request.Type,
            Amount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero),
            Description = request.Description.Trim(),
            Category = request.Category.Trim(),
            Date = request.Date!.Value,
            CreatedByUserId = userId,
        };

        _db.FinanceEntries.Add(entry);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(Get),
            new { houseId, entryId = entry.Id },
            ToResponse(entry, await GetDisplayNameAsync(userId)));
    }

    [HttpPut("{entryId:guid}")]
    public async Task<ActionResult<FinanceEntryResponse>> Update(
        Guid houseId,
        Guid entryId,
        FinanceEntryRequest request)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        if (!Enum.IsDefined(request.Type))
        {
            return BadRequest(new ApiError("finance_type_invalid", "Finance entry type is invalid."));
        }

        var entry = await _db.FinanceEntries
            .FirstOrDefaultAsync(e => e.Id == entryId && e.HouseId == houseId);

        if (entry is null)
        {
            return NotFound();
        }

        entry.Type = request.Type;
        entry.Amount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
        entry.Description = request.Description.Trim();
        entry.Category = request.Category.Trim();
        entry.Date = request.Date!.Value;

        await _db.SaveChangesAsync();

        return Ok(ToResponse(entry, await GetDisplayNameAsync(entry.CreatedByUserId)));
    }

    [HttpDelete("{entryId:guid}")]
    public async Task<IActionResult> Delete(Guid houseId, Guid entryId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var entry = await _db.FinanceEntries
            .FirstOrDefaultAsync(e => e.Id == entryId && e.HouseId == houseId);

        if (entry is null)
        {
            return NotFound();
        }

        _db.FinanceEntries.Remove(entry);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private Guid GetUserId()
        => Guid.Parse(_users.GetUserId(User)!);

    private Task<bool> IsMemberAsync(Guid houseId, Guid userId)
        => _db.HouseMembers.AnyAsync(m => m.HouseId == houseId && m.UserId == userId);

    private async Task<string> GetDisplayNameAsync(Guid userId)
        => await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.DisplayName)
            .FirstOrDefaultAsync() ?? string.Empty;

    private static FinanceEntryResponse ToResponse(FinanceEntry entry, string? createdByName)
        => new(
            entry.Id,
            entry.Type,
            entry.Amount,
            entry.Description,
            entry.Category,
            entry.Date,
            entry.CreatedAt,
            createdByName ?? string.Empty);
}
