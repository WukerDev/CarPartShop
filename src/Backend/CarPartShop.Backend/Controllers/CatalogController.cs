using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using CarPartShop.Backend.Data;
using CarPartShop.Backend.Hubs;
using CarPartShop.Backend.Models;

namespace CarPartShop.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CatalogController : ControllerBase
{
    private static readonly HashSet<string> VagBrands = new(StringComparer.OrdinalIgnoreCase)
    {
        "volkswagen", "vw", "audi", "skoda", "seat", "porsche", "cupra"
    };

    private readonly ShopDbContext _dbContext;
    private readonly IHubContext<ShopHub>? _hubContext;

    public CatalogController(ShopDbContext dbContext, IHubContext<ShopHub>? hubContext = null)
    {
        _dbContext = dbContext;
        _hubContext = hubContext;
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _dbContext.Categories
            .Include(c => c.Parts)
            .OrderBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.Icon,
                PartsCount = c.Parts.Count
            })
            .ToListAsync();

        return Ok(categories);
    }

    [HttpGet("parts")]
    public async Task<IActionResult> GetParts(
        [FromQuery] int? categoryId,
        [FromQuery] string? search,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] bool? inStockOnly,
        [FromQuery] string? carMake,
        [FromQuery] string? carModel,
        [FromQuery] int? carYear,
        [FromQuery] string? sortBy = null)
    {
        var query = _dbContext.CarParts.AsQueryable();

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (minPrice.HasValue && minPrice.Value > 0)
        {
            query = query.Where(p => p.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue && maxPrice.Value > 0)
        {
            query = query.Where(p => p.Price <= maxPrice.Value);
        }

        if (inStockOnly.HasValue && inStockOnly.Value)
        {
            query = query.Where(p => p.StockQuantity > 0);
        }

        var categoriesMap = await _dbContext.Categories.ToDictionaryAsync(c => c.Id);
        var candidates = await query.ToListAsync();
        foreach (var c in candidates)
        {
            if (categoriesMap.TryGetValue(c.CategoryId, out var cat))
            {
                c.Category = cat;
            }
        }

        // Load vehicle ranges if filtering by vehicle & year
        List<VehicleModel>? makeVehicles = null;
        if (!string.IsNullOrWhiteSpace(carMake) && carYear.HasValue && carYear.Value > 1900)
        {
            var allVehicles = await _dbContext.Vehicles.ToListAsync();
            var trimmedMake = carMake.Trim();
            makeVehicles = allVehicles
                .Where(v => v.Make.Equals(trimmedMake, StringComparison.OrdinalIgnoreCase) ||
                            ((trimmedMake.Equals("vw", StringComparison.OrdinalIgnoreCase) || trimmedMake.Equals("volkswagen", StringComparison.OrdinalIgnoreCase)) &&
                             (v.Make.Equals("vw", StringComparison.OrdinalIgnoreCase) || v.Make.Equals("volkswagen", StringComparison.OrdinalIgnoreCase))))
                .ToList();
        }

        IEnumerable<CarPart> filtered = candidates;

        if (!string.IsNullOrWhiteSpace(carMake))
        {
            var makeTrimmed = carMake.Trim();
            var isVw = makeTrimmed.Equals("volkswagen", StringComparison.OrdinalIgnoreCase) ||
                       makeTrimmed.Equals("vw", StringComparison.OrdinalIgnoreCase);
            var isVag = VagBrands.Contains(makeTrimmed);
            var modelTrimmed = string.IsNullOrWhiteSpace(carModel) ? null : carModel.Trim();

            filtered = filtered.Where(p =>
            {
                var comp = p.Compatibility ?? "";
                if (comp.Contains("uniwersaln", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                var matchesMake =
                    comp.Contains(makeTrimmed, StringComparison.OrdinalIgnoreCase) ||
                    (isVw && (comp.Contains("vw", StringComparison.OrdinalIgnoreCase) || comp.Contains("volkswagen", StringComparison.OrdinalIgnoreCase))) ||
                    (isVag && comp.Contains("vag", StringComparison.OrdinalIgnoreCase));

                if (!matchesMake)
                {
                    return false;
                }

                if (modelTrimmed != null)
                {
                    // Match full model name or primary model family token (e.g. "Golf VII" or "Golf" when Compatibility says "VAG ... (Golf, Passat)")
                    var modelMatches = comp.Contains(modelTrimmed, StringComparison.OrdinalIgnoreCase);
                    if (!modelMatches)
                    {
                        var baseToken = modelTrimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                        if (!string.IsNullOrEmpty(baseToken) && baseToken.Length >= 3 && comp.Contains("vag", StringComparison.OrdinalIgnoreCase))
                        {
                            modelMatches = comp.Contains(baseToken, StringComparison.OrdinalIgnoreCase);
                        }
                    }

                    if (!modelMatches)
                    {
                        return false;
                    }
                }

                // Year range check against Vehicles table when seeded
                if (carYear.HasValue && carYear.Value > 1900 && makeVehicles != null && makeVehicles.Count > 0)
                {
                    var yr = carYear.Value;
                    if (modelTrimmed != null)
                    {
                        var modelRows = makeVehicles
                            .Where(v => v.Model.Equals(modelTrimmed, StringComparison.OrdinalIgnoreCase) ||
                                        v.Model.Contains(modelTrimmed, StringComparison.OrdinalIgnoreCase))
                            .ToList();

                        if (modelRows.Count > 0 && !modelRows.Any(v => yr >= v.YearFrom && yr <= v.YearTo))
                        {
                            return false;
                        }
                    }
                    else
                    {
                        // Only Make + Year selected: ensure compatibility isn't restricted solely to models outside this year
                        var modelsInYear = makeVehicles.Where(v => yr >= v.YearFrom && yr <= v.YearTo).Select(v => v.Model).ToList();
                        var modelsOutYear = makeVehicles.Where(v => yr < v.YearFrom || yr > v.YearTo).Select(v => v.Model).ToList();

                        var mentionsAnyActiveModel = modelsInYear.Any(m => comp.Contains(m, StringComparison.OrdinalIgnoreCase));
                        var mentionsOutdatedModel = modelsOutYear.Any(m => comp.Contains(m, StringComparison.OrdinalIgnoreCase));

                        if (mentionsOutdatedModel && !mentionsAnyActiveModel)
                        {
                            return false;
                        }
                    }
                }

                return true;
            });
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            filtered = filtered.Where(p =>
                p.Name.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.PartNumber.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.Manufacturer.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.Compatibility.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(s, StringComparison.OrdinalIgnoreCase));
        }

        filtered = (sortBy?.Trim().ToLowerInvariant()) switch
        {
            "price_asc" => filtered.OrderBy(p => p.Price).ThenBy(p => p.Name),
            "price_desc" => filtered.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            "rating_desc" => filtered.OrderByDescending(p => p.Rating).ThenBy(p => p.Name),
            "newest" => filtered.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
            _ => filtered.OrderBy(p => p.Name)
        };

        var parts = filtered.ToList();

        return Ok(new
        {
            TotalCount = parts.Count,
            Parts = parts.Select(MapPart)
        });
    }

    [HttpGet("parts/{id:int}")]
    public async Task<IActionResult> GetPartById(int id)
    {
        var part = await _dbContext.CarParts.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (part == null)
        {
            return NotFound(new { message = $"Część o ID {id} nie została znaleziona." });
        }

        return Ok(MapPart(part));
    }

    [HttpGet("parts/{id:int}/reviews")]
    public async Task<IActionResult> GetPartReviews(int id)
    {
        var reviews = await _dbContext.ProductReviews
            .Where(r => r.CarPartId == id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                r.CarPartId,
                r.AuthorName,
                r.Rating,
                r.Comment,
                r.CreatedAt
            })
            .ToListAsync();

        return Ok(reviews);
    }

    [HttpPost("parts/{id:int}/reviews")]
    public async Task<IActionResult> AddPartReview(int id, [FromBody] AddReviewRequest request)
    {
        var part = await _dbContext.CarParts.Include(p => p.Reviews).FirstOrDefaultAsync(p => p.Id == id);
        if (part == null)
        {
            return NotFound(new { message = $"Część o ID {id} nie została znaleziona." });
        }

        var author = !string.IsNullOrWhiteSpace(request.AuthorName)
            ? request.AuthorName.Trim()
            : User?.Identity?.Name ?? User?.FindFirst("preferred_username")?.Value ?? "";

        if (string.IsNullOrWhiteSpace(author) || string.IsNullOrWhiteSpace(request.Comment))
        {
            return BadRequest(new { message = "Imię autora oraz treść opinii są wymagane." });
        }

        var rating = Math.Clamp(request.Rating, 1, 5);

        var review = new ProductReview
        {
            CarPartId = id,
            AuthorName = author,
            Rating = rating,
            Comment = request.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.ProductReviews.Add(review);
        await _dbContext.SaveChangesAsync();

        var allRatings = await _dbContext.ProductReviews.Where(r => r.CarPartId == id).Select(r => r.Rating).ToListAsync();
        part.Rating = Math.Round(allRatings.Average(), 1);
        await _dbContext.SaveChangesAsync();

        return Ok(new
        {
            review.Id,
            review.CarPartId,
            review.AuthorName,
            review.Rating,
            review.Comment,
            review.CreatedAt,
            updatedPartRating = part.Rating
        });
    }

    [Authorize(Roles = "admin")]
    [HttpPost("parts")]
    public async Task<IActionResult> CreatePart([FromBody] CreatePartDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.PartNumber))
            return BadRequest(new { message = "Nazwa i numer fabryczny (OEM) są wymagane." });

        if (dto.Price <= 0)
            return BadRequest(new { message = "Cena musi być większa od zera." });

        var category = await _dbContext.Categories.FindAsync(dto.CategoryId);
        if (category == null)
            return BadRequest(new { message = $"Kategoria o ID {dto.CategoryId} nie istnieje." });

        var part = new CarPart
        {
            Name = dto.Name.Trim(),
            PartNumber = dto.PartNumber.Trim(),
            CategoryId = dto.CategoryId,
            Manufacturer = dto.Manufacturer?.Trim() ?? "",
            Price = dto.Price,
            StockQuantity = Math.Max(0, dto.StockQuantity),
            Description = dto.Description?.Trim() ?? "",
            Compatibility = string.IsNullOrWhiteSpace(dto.Compatibility) ? "Uniwersalny" : dto.Compatibility.Trim(),
            ImageUrl = !string.IsNullOrWhiteSpace(dto.ImageUrl) ? dto.ImageUrl.Trim() : "/images/parts/generic-part.svg",
            Rating = 5.0,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.CarParts.Add(part);
        await _dbContext.SaveChangesAsync();

        if (_hubContext?.Clients?.All != null)
        {
            await _hubContext.Clients.All.SendAsync("ReceiveStockUpdate", part.Id, part.StockQuantity);
        }

        part.Category = category;
        return CreatedAtAction(nameof(GetPartById), new { id = part.Id }, MapPart(part));
    }

    [Authorize(Roles = "admin")]
    [HttpPut("parts/{id:int}")]
    public async Task<IActionResult> UpdatePart(int id, [FromBody] UpdatePartDto dto)
    {
        var part = await _dbContext.CarParts.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (part == null)
            return NotFound(new { message = $"Część o ID {id} nie została znaleziona." });

        if (!string.IsNullOrWhiteSpace(dto.Name)) part.Name = dto.Name.Trim();
        if (!string.IsNullOrWhiteSpace(dto.PartNumber)) part.PartNumber = dto.PartNumber.Trim();
        if (dto.CategoryId.HasValue && dto.CategoryId.Value > 0)
        {
            var cat = await _dbContext.Categories.FindAsync(dto.CategoryId.Value);
            if (cat != null)
            {
                part.CategoryId = dto.CategoryId.Value;
                part.Category = cat;
            }
        }
        if (!string.IsNullOrWhiteSpace(dto.Manufacturer)) part.Manufacturer = dto.Manufacturer.Trim();
        if (dto.Price.HasValue && dto.Price.Value > 0) part.Price = dto.Price.Value;
        if (dto.StockQuantity.HasValue) part.StockQuantity = Math.Max(0, dto.StockQuantity.Value);
        if (dto.Description != null) part.Description = dto.Description.Trim();
        if (dto.Compatibility != null) part.Compatibility = dto.Compatibility.Trim();
        if (!string.IsNullOrWhiteSpace(dto.ImageUrl)) part.ImageUrl = dto.ImageUrl.Trim();

        await _dbContext.SaveChangesAsync();

        if (_hubContext?.Clients?.All != null)
        {
            await _hubContext.Clients.All.SendAsync("ReceiveStockUpdate", part.Id, part.StockQuantity);
        }

        return Ok(MapPart(part));
    }

    [Authorize(Roles = "admin")]
    [HttpDelete("parts/{id:int}")]
    public async Task<IActionResult> DeletePart(int id)
    {
        var part = await _dbContext.CarParts.FindAsync(id);
        if (part == null)
            return NotFound(new { message = $"Część o ID {id} nie została znaleziona." });

        var hasOrders = await _dbContext.OrderItems.AnyAsync(i => i.CarPartId == id);
        if (hasOrders)
        {
            return BadRequest(new { message = "Nie można usunąć części powiązanej z istniejącymi zamówieniami w historii. Możesz zamiast tego ustawić stan magazynowy na 0." });
        }

        _dbContext.CarParts.Remove(part);
        await _dbContext.SaveChangesAsync();

        return Ok(new { success = true, message = $"Część {part.Name} została pomyślnie usunięta." });
    }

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

public record AddReviewRequest(string AuthorName, int Rating, string Comment);
public record CreatePartDto(
    string Name,
    string PartNumber,
    int CategoryId,
    string Manufacturer,
    decimal Price,
    int StockQuantity,
    string Description,
    string Compatibility,
    string? ImageUrl = null);

public record UpdatePartDto(
    string? Name = null,
    string? PartNumber = null,
    int? CategoryId = null,
    string? Manufacturer = null,
    decimal? Price = null,
    int? StockQuantity = null,
    string? Description = null,
    string? Compatibility = null,
    string? ImageUrl = null);
