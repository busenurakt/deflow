using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(int companyId, string? search, string? category, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetCategoriesAsync(int companyId, CancellationToken cancellationToken);
    Task<ProductDto?> GetProductByIdAsync(int companyId, int id, CancellationToken cancellationToken);
    Task<ServiceResult<ProductDto>> CreateProductAsync(int companyId, UpsertProductRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<ProductDto>> UpdateProductAsync(int companyId, int id, UpsertProductRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<ProductDto>> UpdateProductStockAsync(int companyId, int id, UpdateProductStockRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteProductAsync(int companyId, int id, string actor, CancellationToken cancellationToken);
    void ClearProductCache();
}
