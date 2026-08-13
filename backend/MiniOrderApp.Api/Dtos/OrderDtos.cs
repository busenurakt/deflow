using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Dtos;

public class CreateOrderRequest
{
    public int? CustomerId { get; init; }

    [Required]
    [MinLength(2)]
    [MaxLength(160)]
    public string CustomerName { get; init; } = string.Empty;

    [Required]
    [MinLength(1)]
    public List<CreateOrderItemRequest> Items { get; init; } = [];
}

public class CreateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}

public class UpdateOrderStatusRequest
{
    [Required]
    [MaxLength(40)]
    public string Status { get; init; } = string.Empty;
}

public record OrderSummaryDto(
    int Id,
    int? CustomerId,
    string CustomerName,
    DateTime CreatedAtUtc,
    string Status,
    decimal TotalAmount,
    int TotalQuantity);

public record OrderDetailDto(
    int Id,
    int? CustomerId,
    string CustomerName,
    DateTime CreatedAtUtc,
    string Status,
    decimal TotalAmount,
    List<OrderItemDto> Items);

public record OrderItemDto(
    int ProductId,
    string ProductStockCode,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public record DailySalesDto(string Label, decimal Revenue, int OrderCount);

public record TopProductDto(string ProductName, int Quantity, decimal Revenue);

public record OrderAnalyticsDto(
    IReadOnlyList<DailySalesDto> DailySales,
    IReadOnlyList<TopProductDto> TopProducts);
