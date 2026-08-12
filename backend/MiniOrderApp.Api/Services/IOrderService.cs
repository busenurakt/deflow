using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IOrderService
{
    Task<ServiceResult<OrderDetailDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderSummaryDto>> GetOrdersAsync(CancellationToken cancellationToken);
    Task<OrderDetailDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken);
}
