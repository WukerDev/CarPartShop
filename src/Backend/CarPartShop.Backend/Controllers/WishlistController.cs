using CarPartShop.Backend.Data;
using CarPartShop.Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarPartShop.Backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class WishlistController : ControllerBase
{
    private readonly ShopDbContext _dbContext;

    public WishlistController(ShopDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public record SyncWishlistDto(List<int> PartIds);

    [HttpGet]
    public async Task<IActionResult> GetWishlist()
    {
        var userId = GetCurrentUsername();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { message = "Zaloguj się, aby odczytać listę życzeń." });
        }

        var uidLower = userId.ToLowerInvariant();
        var items = await _dbContext.UserWishlistItems
            .Include(w => w.CarPart)
            .ThenInclude(p => p!.Category)
            .Where(w => w.UserId.ToLower() == uidLower && w.CarPart != null)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        var parts = items.Select(w => MapPart(w.CarPart!)).ToList();
        return Ok(parts);
    }

    [HttpPost("{partId:int}")]
    public async Task<IActionResult> AddToWishlist(int partId)
    {
        var userId = GetCurrentUsername();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { message = "Zaloguj się, aby zapisać produkt na liście życzeń." });
        }

        var part = await _dbContext.CarParts.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == partId);
        if (part == null)
        {
            return NotFound(new { message = $"Część o ID {partId} nie istnieje." });
        }

        var uidLower = userId.ToLowerInvariant();
        var exists = await _dbContext.UserWishlistItems
            .AnyAsync(w => w.UserId.ToLower() == uidLower && w.CarPartId == partId);

        if (!exists)
        {
            _dbContext.UserWishlistItems.Add(new UserWishlistItem
            {
                UserId = uidLower,
                CarPartId = partId,
                CreatedAt = DateTime.UtcNow
            });
            await _dbContext.SaveChangesAsync();
        }

        return Ok(MapPart(part));
    }

    [HttpPost("sync")]
    public async Task<IActionResult> SyncWishlist([FromBody] SyncWishlistDto dto)
    {
        var userId = GetCurrentUsername();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var uidLower = userId.ToLowerInvariant();
        if (dto?.PartIds != null && dto.PartIds.Count > 0)
        {
            var distinctIds = dto.PartIds.Where(id => id > 0).Distinct().ToList();
            var validPartIds = await _dbContext.CarParts
                .Where(p => distinctIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync();

            var existingIds = await _dbContext.UserWishlistItems
                .Where(w => w.UserId.ToLower() == uidLower)
                .Select(w => w.CarPartId)
                .ToListAsync();

            var existingSet = existingIds.ToHashSet();
            var toAdd = validPartIds
                .Where(id => !existingSet.Contains(id))
                .Select(id => new UserWishlistItem
                {
                    UserId = uidLower,
                    CarPartId = id,
                    CreatedAt = DateTime.UtcNow
                })
                .ToList();

            if (toAdd.Count > 0)
            {
                _dbContext.UserWishlistItems.AddRange(toAdd);
                await _dbContext.SaveChangesAsync();
            }
        }

        return await GetWishlist();
    }

    [HttpDelete("{partId:int}")]
    public async Task<IActionResult> RemoveFromWishlist(int partId)
    {
        var userId = GetCurrentUsername();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var uidLower = userId.ToLowerInvariant();
        var item = await _dbContext.UserWishlistItems
            .FirstOrDefaultAsync(w => w.UserId.ToLower() == uidLower && w.CarPartId == partId);

        if (item != null)
        {
            _dbContext.UserWishlistItems.Remove(item);
            await _dbContext.SaveChangesAsync();
        }

        return Ok(new { success = true, partId });
    }

    private string? GetCurrentUsername() =>
        User?.Identity?.Name ?? User?.FindFirst("preferred_username")?.Value;

    private static object MapPart(CarPart p) => new
    {
        p.Id,
        p.Name,
        p.PartNumber,
        p.CategoryId,
        CategoryName = p.Category?.Name ?? "",
        p.Manufacturer,
        Price = (double)p.Price,
        p.StockQuantity,
        p.Description,
        p.Compatibility,
        p.ImageUrl,
        p.Rating
    };
}
