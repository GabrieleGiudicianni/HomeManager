using System.ComponentModel.DataAnnotations;
using HomeManager.Api.Contracts;
using HomeManager.Api.Services;
using HomeManager.Domain.Entities;
using HomeManager.Infrastructure;
using HomeManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeManager.Api.Controllers;

[ApiController]
[Route("api/houses/{houseId:guid}/chores")]
[Authorize]
public sealed class ChoresController : ControllerBase
{
    private readonly HomeManagerDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public ChoresController(HomeManagerDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public sealed record CreateChoreRequest(
        [Required, StringLength(100, MinimumLength = 1)] string Title,
        [StringLength(500)] string? Notes,
        Guid? AssignedToUserId,
        DateOnly? DueDate,
        ChoreRecurrence Recurrence = ChoreRecurrence.None);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ChoreResponse>>> List(Guid houseId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var chores = await _db.Chores
            .AsNoTracking()
            .Where(c => c.HouseId == houseId && !c.IsArchived)
            .ToListAsync();

        chores = chores
            .OrderBy(c => c.DueDate ?? DateOnly.MaxValue)
            .ThenBy(c => c.CreatedAt)
            .ToList();

        return Ok(await ChoreMapper.BuildResponsesAsync(_db, chores));
    }

    [HttpGet("{choreId:guid}")]
    public async Task<ActionResult<ChoreResponse>> Get(Guid houseId, Guid choreId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var chore = await _db.Chores
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == choreId && c.HouseId == houseId);

        if (chore is null)
        {
            return NotFound();
        }

        var responses = await ChoreMapper.BuildResponsesAsync(_db, new[] { chore });

        return Ok(responses[0]);
    }

    [HttpPost]
    public async Task<ActionResult<ChoreResponse>> Create(Guid houseId, CreateChoreRequest request)
    {
        var userId = GetUserId();

        if (!await IsMemberAsync(houseId, userId))
        {
            return NotFound();
        }

        var title = request.Title.Trim();

        if (title.Length == 0)
        {
            return BadRequest(new { message = "Title cannot be empty." });
        }

        if (request.AssignedToUserId is { } assigneeId && !await IsMemberAsync(houseId, assigneeId))
        {
            return BadRequest(new { message = "Assigned user is not a member of this house." });
        }

        var chore = new Chore
        {
            HouseId = houseId,
            Title = title,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            AssignedToUserId = request.AssignedToUserId,
            DueDate = request.DueDate,
            Recurrence = request.Recurrence,
            CreatedByUserId = userId,
        };

        _db.Chores.Add(chore);
        await _db.SaveChangesAsync();

        var responses = await ChoreMapper.BuildResponsesAsync(_db, new[] { chore });

        return CreatedAtAction(nameof(Get), new { houseId, choreId = chore.Id }, responses[0]);
    }

    [HttpPost("{choreId:guid}/complete")]
    public async Task<ActionResult<ChoreResponse>> Complete(Guid houseId, Guid choreId)
    {
        var userId = GetUserId();

        if (!await IsMemberAsync(houseId, userId))
        {
            return NotFound();
        }

        var chore = await _db.Chores
            .FirstOrDefaultAsync(c => c.Id == choreId && c.HouseId == houseId);

        if (chore is null)
        {
            return NotFound();
        }

        var now = DateTimeOffset.UtcNow;

        _db.ChoreCompletions.Add(new ChoreCompletion
        {
            ChoreId = chore.Id,
            CompletedByUserId = userId,
            CompletedAt = now,
        });

        // Move a recurring chore forward, starting from today when it is already overdue.
        if (chore.Recurrence != ChoreRecurrence.None && chore.DueDate is { } dueDate)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var basis = dueDate > today ? dueDate : today;

            chore.DueDate = chore.Recurrence switch
            {
                ChoreRecurrence.Daily => basis.AddDays(1),
                ChoreRecurrence.Weekly => basis.AddDays(7),
                ChoreRecurrence.Monthly => basis.AddMonths(1),
                _ => chore.DueDate,
            };
        }

        await _db.SaveChangesAsync();

        var responses = await ChoreMapper.BuildResponsesAsync(_db, new[] { chore });

        return Ok(responses[0]);
    }

    [HttpDelete("{choreId:guid}")]
    public async Task<IActionResult> Delete(Guid houseId, Guid choreId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var chore = await _db.Chores
            .FirstOrDefaultAsync(c => c.Id == choreId && c.HouseId == houseId);

        if (chore is null)
        {
            return NotFound();
        }

        _db.Chores.Remove(chore);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private Guid GetUserId()
        => Guid.Parse(_users.GetUserId(User)!);

    private Task<bool> IsMemberAsync(Guid houseId, Guid userId)
        => _db.HouseMembers.AnyAsync(m => m.HouseId == houseId && m.UserId == userId);
}
