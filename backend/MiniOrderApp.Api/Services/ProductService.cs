using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;
using System.Collections.Concurrent;

namespace MiniOrderApp.Api.Services;

public class ProductService(AppDbContext dbContext, IMemoryCache cache, IAuditService auditService) : IProductService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(2);
    private static readonly ConcurrentDictionary<string, byte> ProductCacheKeys = new();
    private const string ProductListCachePrefix = "products:list";
    private const string ProductDetailCachePrefix = "products:detail";

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(int companyId, string? search, string? category, CancellationToken cancellationToken)
    {
        var normalizedSearch = string.IsNullOrWhiteSpace(search)
            ? string.Empty
            : search.Trim().ToLowerInvariant();
        var normalizedCategory = string.IsNullOrWhiteSpace(category)
            ? string.Empty
            : category.Trim().ToLowerInvariant();
        var cacheKey = $"{ProductListCachePrefix}:{companyId}:{normalizedSearch}:{normalizedCategory}";
        ProductCacheKeys.TryAdd(cacheKey, 0);

        return await cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var query = dbContext.Products.AsNoTracking().Where(product => product.CompanyId == companyId);
            if (!string.IsNullOrWhiteSpace(normalizedSearch))
            {
                query = query.Where(product =>
                    product.Name.ToLower().Contains(normalizedSearch) ||
                    product.StockCode.ToLower().Contains(normalizedSearch) ||
                    product.Category.ToLower().Contains(normalizedSearch));
            }

            if (!string.IsNullOrWhiteSpace(normalizedCategory))
            {
                query = query.Where(product => product.Category.ToLower() == normalizedCategory);
            }

            return await query
                .OrderBy(product => product.Name)
                .Select(product => new ProductDto(
                    product.Id,
                    product.StockCode,
                    product.Name,
                    product.Category,
                    product.Price,
                    product.StockQuantity))
                .ToListAsync(cancellationToken);
        }) ?? [];
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync(int companyId, CancellationToken cancellationToken)
    {
        return await dbContext.Products
            .AsNoTracking()
            .Where(product => product.CompanyId == companyId)
            .Select(product => product.Category)
            .Distinct()
            .OrderBy(category => category)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductDto?> GetProductByIdAsync(int companyId, int id, CancellationToken cancellationToken)
    {
        var cacheKey = $"{ProductDetailCachePrefix}:{companyId}:{id}";
        ProductCacheKeys.TryAdd(cacheKey, 0);

        return await cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            return await dbContext.Products
                .AsNoTracking()
                .Where(product => product.CompanyId == companyId && product.Id == id)
                .Select(product => new ProductDto(
                    product.Id,
                    product.StockCode,
                    product.Name,
                    product.Category,
                    product.Price,
                    product.StockQuantity))
                .SingleOrDefaultAsync(cancellationToken);
        });
    }

    public async Task<ServiceResult<ProductDto>> CreateProductAsync(
        int companyId,
        UpsertProductRequest request,
        string actor,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Products.AnyAsync(product => product.CompanyId == companyId && product.StockCode == request.StockCode.Trim(), cancellationToken))
        {
            return ServiceResult<ProductDto>.Failure("Stock code already exists.", ServiceErrorType.Conflict);
        }

        var product = new Product
        {
            CompanyId = companyId,
            StockCode = request.StockCode.Trim(),
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity
        };

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "ProductCreated", "Product", product.Id.ToString(), actor, product.Name, cancellationToken);
        ClearProductCache();

        return ServiceResult<ProductDto>.Success(MapProduct(product));
    }

    public async Task<ServiceResult<ProductDto>> UpdateProductAsync(
        int companyId,
        int id,
        UpsertProductRequest request,
        string actor,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.SingleOrDefaultAsync(product => product.CompanyId == companyId && product.Id == id, cancellationToken);
        if (product is null)
        {
            return ServiceResult<ProductDto>.Failure("Product not found.", ServiceErrorType.NotFound);
        }

        if (await dbContext.Products.AnyAsync(entry => entry.CompanyId == companyId && entry.Id != id && entry.StockCode == request.StockCode.Trim(), cancellationToken))
        {
            return ServiceResult<ProductDto>.Failure("Stock code already exists.", ServiceErrorType.Conflict);
        }

        product.StockCode = request.StockCode.Trim();
        product.Name = request.Name.Trim();
        product.Category = request.Category.Trim();
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "ProductUpdated", "Product", product.Id.ToString(), actor, product.Name, cancellationToken);
        ClearProductCache();

        return ServiceResult<ProductDto>.Success(MapProduct(product));
    }

    public async Task<ServiceResult<ProductDto>> UpdateProductStockAsync(
        int companyId,
        int id,
        UpdateProductStockRequest request,
        string actor,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.SingleOrDefaultAsync(product => product.CompanyId == companyId && product.Id == id, cancellationToken);
        if (product is null)
        {
            return ServiceResult<ProductDto>.Failure("Product not found.", ServiceErrorType.NotFound);
        }

        product.StockQuantity = request.StockQuantity;
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "StockUpdated", "Product", product.Id.ToString(), actor, request.Reason, cancellationToken);
        ClearProductCache();

        return ServiceResult<ProductDto>.Success(MapProduct(product));
    }

    public async Task<ServiceResult<bool>> DeleteProductAsync(int companyId, int id, string actor, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.SingleOrDefaultAsync(product => product.CompanyId == companyId && product.Id == id, cancellationToken);
        if (product is null)
        {
            return ServiceResult<bool>.Failure("Product not found.", ServiceErrorType.NotFound);
        }

        var hasOrders = await dbContext.OrderItems.AnyAsync(item => item.ProductId == id && item.Order.CompanyId == companyId, cancellationToken);
        if (hasOrders)
        {
            return ServiceResult<bool>.Failure("Product has order history and cannot be deleted.", ServiceErrorType.Conflict);
        }

        dbContext.Products.Remove(product);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "ProductDeleted", "Product", id.ToString(), actor, product.Name, cancellationToken);
        ClearProductCache();

        return ServiceResult<bool>.Success(true);
    }

    public void ClearProductCache()
    {
        foreach (var cacheKey in ProductCacheKeys.Keys)
        {
            cache.Remove(cacheKey);
            ProductCacheKeys.TryRemove(cacheKey, out _);
        }
    }

    private static ProductDto MapProduct(Product product)
    {
        return new ProductDto(
            product.Id,
            product.StockCode,
            product.Name,
            product.Category,
            product.Price,
            product.StockQuantity);
    }
}
