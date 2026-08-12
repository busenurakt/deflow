using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using System.Collections.Concurrent;

namespace MiniOrderApp.Api.Services;

public class ProductService(AppDbContext dbContext, IMemoryCache cache) : IProductService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(2);
    private static readonly ConcurrentDictionary<string, byte> ProductCacheKeys = new();
    private const string ProductListCachePrefix = "products:list";
    private const string ProductDetailCachePrefix = "products:detail";

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search, CancellationToken cancellationToken)
    {
        var normalizedSearch = string.IsNullOrWhiteSpace(search)
            ? string.Empty
            : search.Trim().ToLowerInvariant();
        var cacheKey = $"{ProductListCachePrefix}:{normalizedSearch}";
        ProductCacheKeys.TryAdd(cacheKey, 0);

        return await cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var query = dbContext.Products.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(normalizedSearch))
            {
                query = query.Where(product =>
                    product.Name.ToLower().Contains(normalizedSearch) ||
                    product.StockCode.ToLower().Contains(normalizedSearch));
            }

            return await query
                .OrderBy(product => product.Name)
                .Select(product => new ProductDto(
                    product.Id,
                    product.StockCode,
                    product.Name,
                    product.Price,
                    product.StockQuantity))
                .ToListAsync(cancellationToken);
        }) ?? [];
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken)
    {
        var cacheKey = $"{ProductDetailCachePrefix}:{id}";
        ProductCacheKeys.TryAdd(cacheKey, 0);

        return await cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            return await dbContext.Products
                .AsNoTracking()
                .Where(product => product.Id == id)
                .Select(product => new ProductDto(
                    product.Id,
                    product.StockCode,
                    product.Name,
                    product.Price,
                    product.StockQuantity))
                .SingleOrDefaultAsync(cancellationToken);
        });
    }

    public void ClearProductCache()
    {
        foreach (var cacheKey in ProductCacheKeys.Keys)
        {
            cache.Remove(cacheKey);
            ProductCacheKeys.TryRemove(cacheKey, out _);
        }
    }
}
