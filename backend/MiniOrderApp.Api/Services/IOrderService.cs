using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IOrderService
{
    Task<ServiceResult<OrderDetailDto>> CreateOrderAsync(CreateOrderRequest request, string actor, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderSummaryDto>> GetOrdersAsync(string? status, CancellationToken cancellationToken);
    Task<OrderDetailDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<OrderDetailDto>> UpdateOrderStatusAsync(int id, UpdateOrderStatusRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<OrderDetailDto>> CancelOrderAsync(int id, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteOrderAsync(int id, string actor, CancellationToken cancellationToken);
    Task<OrderAnalyticsDto> GetAnalyticsAsync(CancellationToken cancellationToken);
}
