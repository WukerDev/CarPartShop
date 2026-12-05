using CarPartShop.Backend.Data;
using CarPartShop.Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarPartShop.Backend.Controllers;

[Authorize(Roles = "admin")]
[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly ShopDbContext _dbContext;

    public AdminController(ShopDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public record CreateCouponDto(
        string Code,
        string Description,
        decimal DiscountPercent = 0,
        decimal DiscountFixed = 0,
        decimal MinOrderAmount = 0,
        int? MaxUses = null);

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var orders = await _dbContext.Orders
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var parts = await _dbContext.CarParts
            .Include(p => p.Category)
            .ToListAsync();

        var returns = await _dbContext.ReturnRequests
            .Include(r => r.Order)
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync();

        var usersCount = await _dbContext.ShopUsers.CountAsync();
        var reviewsCount = await _dbContext.ProductReviews.CountAsync();
        var couponsCount = await _dbContext.Coupons.CountAsync(c => c.IsActive);

        var revenueStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Paid", "Processing", "Shipped", "Delivered"
        };

        var paidOrders = orders.Where(o => revenueStatuses.Contains(o.Status)).ToList();
        var totalRevenue = paidOrders.Sum(o => o.TotalPrice);
        var avgOrderValue = paidOrders.Count > 0 ? Math.Round(totalRevenue / paidOrders.Count, 2) : 0m;

        var ordersByStatus = orders
            .GroupBy(o => o.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        var topSellingParts = orders
            .Where(o => o.Status != "Cancelled" && o.Status != "Returned")
            .SelectMany(o => o.Items)
            .GroupBy(i => new { i.CarPartId, i.PartName, i.PartNumber })
            .Select(g => new
            {
                PartId = g.Key.CarPartId,
                g.Key.PartName,
                g.Key.PartNumber,
                SoldQuantity = g.Sum(x => x.Quantity),
                Revenue = (double)g.Sum(x => x.TotalPrice)
            })
            .OrderByDescending(x => x.SoldQuantity)
            .ThenByDescending(x => x.Revenue)
            .Take(5)
            .ToList();

        var lowStockParts = parts
            .Where(p => p.StockQuantity <= 8)
            .OrderBy(p => p.StockQuantity)
            .ThenBy(p => p.Name)
            .Take(10)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.PartNumber,
                p.Manufacturer,
                CategoryName = p.Category?.Name ?? "",
                Price = (double)p.Price,
                p.StockQuantity
            })
            .ToList();

        var returnRequests = returns.Select(r => new
        {
            r.Id,
            r.OrderId,
            CustomerName = r.Order?.CustomerName ?? "",
            CustomerEmail = r.Order?.Email ?? "",
            OrderTotal = (double)(r.Order?.TotalPrice ?? 0m),
            r.Reason,
            r.Comments,
            AdminNotes = r.AdminNotes ?? "",
            r.Status,
            RequestedAt = r.RequestedAt.ToString("yyyy-MM-dd HH:mm"),
            ResolvedAt = r.ResolvedAt?.ToString("yyyy-MM-dd HH:mm") ?? ""
        }).ToList();

        return Ok(new
        {
            totalRevenue = (double)totalRevenue,
            totalOrders = orders.Count,
            paidOrdersCount = paidOrders.Count,
            averageOrderValue = (double)avgOrderValue,
            totalParts = parts.Count,
            totalStockUnits = parts.Sum(p => p.StockQuantity),
            totalUsers = usersCount,
            totalReviews = reviewsCount,
            activeCouponsCount = couponsCount,
            pendingReturnsCount = returns.Count(r => r.Status == "Pending"),
            lowStockCount = parts.Count(p => p.StockQuantity <= 5),
            ordersByStatus,
            topSellingParts,
            lowStockParts,
            returnRequests
        });
    }

    [HttpGet("coupons")]
    public async Task<IActionResult> GetCoupons()
    {
        var coupons = await _dbContext.Coupons
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Code)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.Description,
                DiscountPercent = (double)c.DiscountPercent,
                DiscountFixed = (double)c.DiscountFixed,
                MinOrderAmount = (double)c.MinOrderAmount,
                c.IsActive,
                c.MaxUses,
                c.UsedCount,
                ExpiresAt = c.ExpiresAt.HasValue ? c.ExpiresAt.Value.ToString("yyyy-MM-dd") : ""
            })
            .ToListAsync();

        return Ok(coupons);
    }

    [HttpPost("coupons")]
    public async Task<IActionResult> CreateCoupon([FromBody] CreateCouponDto dto)
    {
        var code = dto?.Code?.Trim().ToUpperInvariant() ?? "";
        if (code.Length < 3 || code.Length > 30)
        {
            return BadRequest(new { message = "Kod kuponu musi mieć od 3 do 30 znaków." });
        }

        if (string.IsNullOrWhiteSpace(dto?.Description))
        {
            return BadRequest(new { message = "Opis kuponu jest wymagany." });
        }

        if (dto.DiscountPercent <= 0 && dto.DiscountFixed <= 0)
        {
            return BadRequest(new { message = "Podaj rabat procentowy lub kwotowy większy od zera." });
        }

        if (dto.DiscountPercent > 90)
        {
            return BadRequest(new { message = "Rabat procentowy nie może przekraczać 90%." });
        }

        var exists = await _dbContext.Coupons.AnyAsync(c => c.Code.ToUpper() == code);
        if (exists)
        {
            return Conflict(new { message = $"Kupon o kodzie '{code}' już istnieje." });
        }

        var coupon = new Coupon
        {
            Code = code,
            Description = dto.Description.Trim(),
            DiscountPercent = Math.Max(0, dto.DiscountPercent),
            DiscountFixed = Math.Max(0, dto.DiscountFixed),
            MinOrderAmount = Math.Max(0, dto.MinOrderAmount),
            MaxUses = dto.MaxUses > 0 ? dto.MaxUses : null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Coupons.Add(coupon);
        await _dbContext.SaveChangesAsync();

        return StatusCode(201, new
        {
            coupon.Id,
            coupon.Code,
            coupon.Description,
            DiscountPercent = (double)coupon.DiscountPercent,
            DiscountFixed = (double)coupon.DiscountFixed,
            MinOrderAmount = (double)coupon.MinOrderAmount,
            coupon.IsActive,
            coupon.MaxUses,
            coupon.UsedCount
        });
    }

    [HttpPut("coupons/{id:int}/toggle")]
    public async Task<IActionResult> ToggleCoupon(int id)
    {
        var coupon = await _dbContext.Coupons.FindAsync(id);
        if (coupon == null)
        {
            return NotFound(new { message = "Kupon nie istnieje." });
        }

        coupon.IsActive = !coupon.IsActive;
        await _dbContext.SaveChangesAsync();

        return Ok(new { coupon.Id, coupon.Code, coupon.IsActive });
    }

    [HttpDelete("coupons/{id:int}")]
    public async Task<IActionResult> DeleteCoupon(int id)
    {
        var coupon = await _dbContext.Coupons.FindAsync(id);
        if (coupon == null)
        {
            return NotFound(new { message = "Kupon nie istnieje." });
        }

        _dbContext.Coupons.Remove(coupon);
        await _dbContext.SaveChangesAsync();

        return Ok(new { success = true, id });
    }
}
