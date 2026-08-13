using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search, string? category, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<ProductDto>> CreateProductAsync(UpsertProductRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<ProductDto>> UpdateProductAsync(int id, UpsertProductRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<ProductDto>> UpdateProductStockAsync(int id, UpdateProductStockRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteProductAsync(int id, string actor, CancellationToken cancellationToken);
    void ClearProductCache();
}
