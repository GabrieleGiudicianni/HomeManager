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
[Route("api/houses/{houseId:guid}/shopping-items")]
[Authorize]
public sealed class ShoppingItemsController : ControllerBase
{
    private readonly HomeManagerDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public ShoppingItemsController(HomeManagerDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public sealed record ShoppingItemRequest(
        [Required(ErrorMessage = "required"), StringLength(100, MinimumLength = 1, ErrorMessage = "length_invalid")]
        string Name,
        [StringLength(50, ErrorMessage = "length_invalid")] string? Quantity);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShoppingItemResponse>>> List(Guid houseId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var items = await _db.ShoppingItems
            .AsNoTracking()
            .Where(i => i.HouseId == houseId)
            .ToListAsync();

        // Ordering happens in memory: SQLite cannot sort DateTimeOffset values.
        var ordered = items
            .OrderBy(i => i.IsPurchased)
            .ThenBy(i => i.CreatedAt)
            .Select(ToResponse)
            .ToList();

        return Ok(ordered);
    }

    [HttpGet("{itemId:guid}")]
    public async Task<ActionResult<ShoppingItemResponse>> Get(Guid houseId, Guid itemId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var item = await _db.ShoppingItems
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == itemId && i.HouseId == houseId);

        if (item is null)
        {
            return NotFound();
        }

        return Ok(ToResponse(item));
    }

    [HttpPost]
    public async Task<ActionResult<ShoppingItemResponse>> Create(Guid houseId, ShoppingItemRequest request)
    {
        var userId = GetUserId();

        if (!await IsMemberAsync(houseId, userId))
        {
            return NotFound();
        }

        var name = request.Name.Trim();

        if (name.Length == 0)
        {
            return BadRequest(new ApiError("shopping_item_name_required", "Item name cannot be empty."));
        }

        var item = new ShoppingItem
        {
            HouseId = houseId,
            Name = name,
            Quantity = string.IsNullOrWhiteSpace(request.Quantity) ? null : request.Quantity.Trim(),
            CreatedByUserId = userId,
        };

        _db.ShoppingItems.Add(item);
        await _db.SaveChangesAsync();

        var response = ToResponse(item);

        return CreatedAtAction(nameof(Get), new { houseId, itemId = item.Id }, response);
    }

    /// <summary>
    /// Toggles the purchased state. Any member of the house can do it.
    /// </summary>
    [HttpPost("{itemId:guid}/toggle")]
    public async Task<ActionResult<ShoppingItemResponse>> Toggle(Guid houseId, Guid itemId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var item = await _db.ShoppingItems
            .FirstOrDefaultAsync(i => i.Id == itemId && i.HouseId == houseId);

        if (item is null)
        {
            return NotFound();
        }

        item.IsPurchased = !item.IsPurchased;

        await _db.SaveChangesAsync();

        return Ok(ToResponse(item));
    }

    [HttpDelete("purchased")]
    public async Task<IActionResult> ClearPurchased(Guid houseId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var purchased = await _db.ShoppingItems
            .Where(i => i.HouseId == houseId && i.IsPurchased)
            .ToListAsync();

        if (purchased.Count > 0)
        {
            _db.ShoppingItems.RemoveRange(purchased);
            await _db.SaveChangesAsync();
        }

        return NoContent();
    }

    [HttpDelete("{itemId:guid}")]
    public async Task<IActionResult> Delete(Guid houseId, Guid itemId)
    {
        if (!await IsMemberAsync(houseId, GetUserId()))
        {
            return NotFound();
        }

        var item = await _db.ShoppingItems
            .FirstOrDefaultAsync(i => i.Id == itemId && i.HouseId == houseId);

        if (item is null)
        {
            return NotFound();
        }

        _db.ShoppingItems.Remove(item);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private Guid GetUserId()
        => Guid.Parse(_users.GetUserId(User)!);

    private Task<bool> IsMemberAsync(Guid houseId, Guid userId)
        => _db.HouseMembers.AnyAsync(m => m.HouseId == houseId && m.UserId == userId);

    private static ShoppingItemResponse ToResponse(ShoppingItem item)
        => new(item.Id, item.Name, item.Quantity, item.IsPurchased, item.CreatedAt);
}
