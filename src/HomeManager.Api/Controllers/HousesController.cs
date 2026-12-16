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
[Route("api/houses")]
[Authorize]
public sealed class HousesController : ControllerBase
{
    private readonly HomeManagerDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public HousesController(HomeManagerDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public sealed record HouseSummary(Guid Id, string Name, HouseRole Role);

    public sealed record MemberResponse(Guid UserId, string DisplayName, string Role, DateTimeOffset JoinedAt);

    public sealed record HouseDetails(
        Guid Id,
        string Name,
        Guid OwnerId,
        DateTimeOffset CreatedAt,
        IReadOnlyList<MemberResponse> Members);

    public sealed record CreateHouseRequest(
        [Required(ErrorMessage = "required"), StringLength(100, MinimumLength = 1, ErrorMessage = "length_invalid")]
        string Name);

    public sealed record CreateInvitationRequest(int? ExpiresInDays);

    public sealed record InvitationResponse(string Code, DateTimeOffset ExpiresAt);

    public sealed record JoinHouseRequest(
        [Required(ErrorMessage = "required"), StringLength(16, MinimumLength = 4, ErrorMessage = "length_invalid")]
        string Code);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<HouseSummary>>> List()
    {
        var userId = GetUserId();

        var houses = await _db.HouseMembers
            .Where(m => m.UserId == userId)
            .Join(
                _db.Houses,
                member => member.HouseId,
                house => house.Id,
                (member, house) => new HouseSummary(house.Id, house.Name, member.Role))
            .ToListAsync();

        return Ok(houses);
    }

    [HttpPost]
    public async Task<ActionResult<HouseSummary>> Create(CreateHouseRequest request)
    {
        var userId = GetUserId();
        var name = request.Name.Trim();

        if (name.Length == 0)
        {
            return BadRequest(new ApiError("house_name_required", "House name cannot be empty."));
        }

        var house = new House
        {
            Name = name,
            OwnerId = userId,
        };

        house.Members.Add(new HouseMember
        {
            HouseId = house.Id,
            UserId = userId,
            Role = HouseRole.Owner,
        });

        _db.Houses.Add(house);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(Get),
            new { id = house.Id },
            new HouseSummary(house.Id, house.Name, HouseRole.Owner));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<HouseDetails>> Get(Guid id)
    {
        var userId = GetUserId();
        var role = await GetRoleAsync(id, userId);

        if (role is null)
        {
            return NotFound();
        }

        var house = await _db.Houses
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new { h.Id, h.Name, h.OwnerId, h.CreatedAt })
            .FirstOrDefaultAsync();

        if (house is null)
        {
            return NotFound();
        }

        var members = await (
            from member in _db.HouseMembers
            join user in _db.Users on member.UserId equals user.Id
            where member.HouseId == id
            select new MemberResponse(user.Id, user.DisplayName, member.Role.ToString(), member.JoinedAt))
            .ToListAsync();

        // Ordering happens in memory: SQLite cannot sort DateTimeOffset values.
        members = members.OrderBy(m => m.JoinedAt).ToList();

        return Ok(new HouseDetails(house.Id, house.Name, house.OwnerId, house.CreatedAt, members));
    }

    [HttpPost("{id:guid}/invitations")]
    public async Task<ActionResult<InvitationResponse>> CreateInvitation(Guid id, CreateInvitationRequest request)
    {
        var userId = GetUserId();
        var role = await GetRoleAsync(id, userId);

        if (role is null)
        {
            return NotFound();
        }

        if (role != HouseRole.Owner)
        {
            return Forbid();
        }

        var days = request.ExpiresInDays ?? 7;

        if (days is < 1 or > 30)
        {
            return BadRequest(new ApiError("invitation_expires_range", "ExpiresInDays must be between 1 and 30."));
        }

        var code = InvitationCodes.Generate();

        var invitation = new Invitation
        {
            HouseId = id,
            CodeHash = InvitationCodes.Hash(code),
            CreatedByUserId = userId,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(days),
        };

        _db.Invitations.Add(invitation);
        await _db.SaveChangesAsync();

        return Ok(new InvitationResponse(code, invitation.ExpiresAt));
    }

    [HttpPost("join")]
    public async Task<ActionResult<HouseSummary>> Join(JoinHouseRequest request)
    {
        var userId = GetUserId();
        var codeHash = InvitationCodes.Hash(request.Code);

        var invitation = await _db.Invitations
            .Include(i => i.House)
            .FirstOrDefaultAsync(i => i.CodeHash == codeHash);

        if (invitation is null)
        {
            return NotFound(new ApiError("invitation_invalid", "Invalid invitation code."));
        }

        if (invitation.IsUsed)
        {
            return Conflict(new ApiError("invitation_used", "Invitation has already been used."));
        }

        if (invitation.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return BadRequest(new ApiError("invitation_expired", "Invitation has expired."));
        }

        var alreadyMember = await _db.HouseMembers
            .AnyAsync(m => m.HouseId == invitation.HouseId && m.UserId == userId);

        if (alreadyMember)
        {
            return Conflict(new ApiError("already_member", "You are already a member of this house."));
        }

        invitation.UsedByUserId = userId;
        invitation.UsedAt = DateTimeOffset.UtcNow;

        _db.HouseMembers.Add(new HouseMember
        {
            HouseId = invitation.HouseId,
            UserId = userId,
            Role = HouseRole.Member,
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new ApiError("invitation_failed", "Invitation could not be used. Please try again."));
        }

        var house = invitation.House!;

        return Ok(new HouseSummary(house.Id, house.Name, HouseRole.Member));
    }

    private Guid GetUserId()
        => Guid.Parse(_users.GetUserId(User)!);

    private Task<HouseRole?> GetRoleAsync(Guid houseId, Guid userId)
        => _db.HouseMembers
            .Where(m => m.HouseId == houseId && m.UserId == userId)
            .Select(m => (HouseRole?)m.Role)
            .FirstOrDefaultAsync();
}
