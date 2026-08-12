using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Dtos;

public class CreateOrderRequest
{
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

public record OrderSummaryDto(
    int Id,
    string CustomerName,
    DateTime CreatedAtUtc,
    decimal TotalAmount,
    int TotalQuantity);

public record OrderDetailDto(
    int Id,
    string CustomerName,
    DateTime CreatedAtUtc,
    decimal TotalAmount,
    List<OrderItemDto> Items);

public record OrderItemDto(
    int ProductId,
    string ProductStockCode,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);
