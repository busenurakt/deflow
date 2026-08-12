using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search, CancellationToken cancellationToken);
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken);
    void ClearProductCache();
}
