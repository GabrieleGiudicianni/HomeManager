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

    /// <summary>
    /// Fields shared by chore creation and editing: every member of the house
    /// can change any chore.
    /// </summary>
    public sealed record ChoreRequest(
        [Required(ErrorMessage = "required"), StringLength(100, MinimumLength = 1, ErrorMessage = "length_invalid")]
        string Title,
        [StringLength(500, ErrorMessage = "length_invalid")] string? Notes,
        DateOnly? DueDate,
        ChoreRecurrence Recurrence = ChoreRecurrence.None,
        ChorePriority Priority = ChorePriority.Normal);

    public sealed record UpdateStatusRequest(ChoreStatus Status);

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
    public async Task<ActionResult<ChoreResponse>> Create(Guid houseId, ChoreRequest request)
    {
        var userId = GetUserId();

        if (!await IsMemberAsync(houseId, userId))
        {
            return NotFound();
        }

        var title = request.Title.Trim();

        if (title.Length == 0)
        {
            return BadRequest(new ApiError("chore_title_required", "Title cannot be empty."));
        }

        var chore = new Chore
        {
            HouseId = houseId,
            Title = title,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            DueDate = request.DueDate,
            Recurrence = request.Recurrence,
            Priority = request.Priority,
            CreatedByUserId = userId,
        };

        _db.Chores.Add(chore);
        await _db.SaveChangesAsync();

        var responses = await ChoreMapper.BuildResponsesAsync(_db, new[] { chore });

        return CreatedAtAction(nameof(Get), new { houseId, choreId = chore.Id }, responses[0]);
    }

    /// <summary>
    /// Replaces the editable fields of a chore. The workflow status is changed
    /// separately, through <see cref="ChangeStatus"/>.
    /// </summary>
    [HttpPut("{choreId:guid}")]
    public async Task<ActionResult<ChoreResponse>> Update(Guid houseId, Guid choreId, ChoreRequest request)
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

        var title = request.Title.Trim();

        if (title.Length == 0)
        {
            return BadRequest(new ApiError("chore_title_required", "Title cannot be empty."));
        }

        chore.Title = title;
        chore.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        chore.DueDate = request.DueDate;
        chore.Recurrence = request.Recurrence;
        chore.Priority = request.Priority;

        await _db.SaveChangesAsync();

        var responses = await ChoreMapper.BuildResponsesAsync(_db, new[] { chore });

        return Ok(responses[0]);
    }

    /// <summary>
    /// Moves a chore between "to do" and "in progress". Any member can do it.
    /// </summary>
    [HttpPost("{choreId:guid}/status")]
    public async Task<ActionResult<ChoreResponse>> ChangeStatus(
        Guid houseId,
        Guid choreId,
        UpdateStatusRequest request)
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

        chore.Status = request.Status;

        await _db.SaveChangesAsync();

        var responses = await ChoreMapper.BuildResponsesAsync(_db, new[] { chore });

        return Ok(responses[0]);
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

        // The chore is done: a recurring one comes back as "to do" for its next
        // occurrence, a one-off one stays done through its completion history.
        chore.Status = ChoreStatus.Todo;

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
