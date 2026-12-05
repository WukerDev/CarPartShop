using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using CarPartShop.Backend.Data;
using CarPartShop.Backend.Protos;

namespace CarPartShop.Backend.Services;

public class CatalogGrpcService : CatalogService.CatalogServiceBase
{
    private readonly ShopDbContext _dbContext;

    public CatalogGrpcService(ShopDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public override async Task<GetCategoriesResponse> GetCategories(GetCategoriesRequest request, ServerCallContext context)
    {
        var categories = await _dbContext.Categories
            .Include(c => c.Parts)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var response = new GetCategoriesResponse();
        foreach (var cat in categories)
        {
            response.Categories.Add(new CategoryModel
            {
                Id = cat.Id,
                Name = cat.Name,
                Slug = cat.Slug,
                Description = cat.Description,
                Icon = cat.Icon,
                PartsCount = cat.Parts.Count
            });
        }

        return response;
    }

    public override async Task<GetPartsResponse> GetParts(GetPartsRequest request, ServerCallContext context)
    {
        var query = _dbContext.CarParts.Include(p => p.Category).AsQueryable();

        if (request.HasCategoryId && request.CategoryId > 0)
        {
            query = query.Where(p => p.CategoryId == request.CategoryId);
        }

        if (request.HasMinPrice && request.MinPrice > 0)
        {
            query = query.Where(p => (double)p.Price >= request.MinPrice);
        }

        if (request.HasMaxPrice && request.MaxPrice > 0)
        {
            query = query.Where(p => (double)p.Price <= request.MaxPrice);
        }

        if (request.HasInStockOnly && request.InStockOnly)
        {
            query = query.Where(p => p.StockQuantity > 0);
        }

        var parts = await query.ToListAsync();
        if (request.HasSearch && !string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            parts = parts.Where(p =>
                p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.PartNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.Manufacturer.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.Compatibility.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        parts = parts.OrderBy(p => p.Name).ToList();
        var totalCount = parts.Count;

        var response = new GetPartsResponse
        {
            TotalCount = totalCount
        };

        foreach (var p in parts)
        {
            response.Parts.Add(new CarPartModel
            {
                Id = p.Id,
                Name = p.Name,
                PartNumber = p.PartNumber,
                CategoryId = p.CategoryId,
                CategoryName = p.Category?.Name ?? string.Empty,
                Manufacturer = p.Manufacturer,
                Price = (double)p.Price,
                StockQuantity = p.StockQuantity,
                Description = p.Description,
                Compatibility = p.Compatibility,
                ImageUrl = p.ImageUrl,
                Rating = p.Rating
            });
        }

        return response;
    }

    public override async Task<GetPartByIdResponse> GetPartById(GetPartByIdRequest request, ServerCallContext context)
    {
        var part = await _dbContext.CarParts
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == request.Id);

        if (part == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Część o ID {request.Id} nie została znaleziona."));
        }

        return new GetPartByIdResponse
        {
            Part = new CarPartModel
            {
                Id = part.Id,
                Name = part.Name,
                PartNumber = part.PartNumber,
                CategoryId = part.CategoryId,
                CategoryName = part.Category?.Name ?? string.Empty,
                Manufacturer = part.Manufacturer,
                Price = (double)part.Price,
                StockQuantity = part.StockQuantity,
                Description = part.Description,
                Compatibility = part.Compatibility,
                ImageUrl = part.ImageUrl,
                Rating = part.Rating
            }
        };
    }
}
