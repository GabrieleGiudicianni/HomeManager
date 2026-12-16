using HomeManager.Api.Contracts;
using HomeManager.Api.Services;
using HomeManager.Infrastructure;
using HomeManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeManager.Api.Controllers;

[ApiController]
[Route("api/agenda")]
[Authorize]
public sealed class AgendaController : ControllerBase
{
    private readonly HomeManagerDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public AgendaController(HomeManagerDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public sealed record AgendaChore(Guid HouseId, string HouseName, ChoreResponse Chore);

    /// <summary>
    /// Chores of all houses of the current user that are due within the given number of days.
    /// Completed chores are included: the client decides their state from the last completion.
    /// </summary>
    [HttpGet("chores")]
    public async Task<ActionResult<IReadOnlyList<AgendaChore>>> Chores([FromQuery] int days = 7)
    {
        if (days is < 1 or > 60)
        {
            return BadRequest(new ApiError("days_out_of_range", "Days must be between 1 and 60."));
        }

        var userId = GetUserId();
        var limit = DateOnly.FromDateTime(DateTime.Now).AddDays(days);

        var rows = await (
            from chore in _db.Chores
            join house in _db.Houses on chore.HouseId equals house.Id
            join member in _db.HouseMembers on chore.HouseId equals member.HouseId
            where member.UserId == userId
                && !chore.IsArchived
                && chore.DueDate != null
                && chore.DueDate <= limit
            orderby chore.DueDate
            select new { Chore = chore, house.Name })
            .AsNoTracking()
            .ToListAsync();

        var responses = await ChoreMapper.BuildResponsesAsync(
            _db,
            rows.Select(r => r.Chore).ToList());

        var byId = responses.ToDictionary(r => r.Id);

        var items = rows
            .Select(r => new AgendaChore(r.Chore.HouseId, r.Name, byId[r.Chore.Id]))
            .ToList();

        return Ok(items);
    }

    private Guid GetUserId()
        => Guid.Parse(_users.GetUserId(User)!);
}
