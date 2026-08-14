using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IOrderService
{
    Task<ServiceResult<OrderDetailDto>> CreateOrderAsync(int companyId, CreateOrderRequest request, string actor, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderSummaryDto>> GetOrdersAsync(int companyId, string? status, DateTime? from, DateTime? to, CancellationToken cancellationToken);
    Task<OrderDetailDto?> GetOrderByIdAsync(int companyId, int id, CancellationToken cancellationToken);
    Task<ServiceResult<OrderDetailDto>> UpdateOrderStatusAsync(int companyId, int id, UpdateOrderStatusRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<OrderDetailDto>> CancelOrderAsync(int companyId, int id, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteOrderAsync(int companyId, int id, string actor, CancellationToken cancellationToken);
    Task<OrderAnalyticsDto> GetAnalyticsAsync(int companyId, CancellationToken cancellationToken);
}
