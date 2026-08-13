using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search, string? category, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<ProductDto>> UpdateProductStockAsync(int id, UpdateProductStockRequest request, CancellationToken cancellationToken);
    void ClearProductCache();
}
