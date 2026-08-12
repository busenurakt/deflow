using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Services;

public class OrderService(
    AppDbContext dbContext,
    IProductService productService) : IOrderService
{
    public async Task<ServiceResult<OrderDetailDto>> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return ServiceResult<OrderDetailDto>.Failure("Customer name is required.", ServiceErrorType.Validation);
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            return ServiceResult<OrderDetailDto>.Failure("Order must contain at least one product.", ServiceErrorType.Validation);
        }

        var normalizedItems = request.Items
            .GroupBy(item => item.ProductId)
            .Select(group => new CreateOrderItemRequest
            {
                ProductId = group.Key,
                Quantity = group.Sum(item => item.Quantity)
            })
            .ToList();

        if (normalizedItems.Any(item => item.Quantity <= 0))
        {
            return ServiceResult<OrderDetailDto>.Failure("Order item quantities must be greater than zero.", ServiceErrorType.Validation);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var productIds = normalizedItems.Select(item => item.ProductId).ToList();
        var products = await dbContext.Products
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        var missingProductIds = productIds.Except(products.Keys).ToList();
        if (missingProductIds.Count > 0)
        {
            return ServiceResult<OrderDetailDto>.Failure(
                $"Product not found: {string.Join(", ", missingProductIds)}.",
                ServiceErrorType.NotFound);
        }

        foreach (var item in normalizedItems)
        {
            var product = products[item.ProductId];
            if (product.StockQuantity < item.Quantity)
            {
                return ServiceResult<OrderDetailDto>.Failure(
                    $"Insufficient stock for {product.Name}. Available: {product.StockQuantity}, requested: {item.Quantity}.",
                    ServiceErrorType.Conflict);
            }
        }

        var order = new Order
        {
            CustomerName = request.CustomerName.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        foreach (var item in normalizedItems)
        {
            var product = products[item.ProductId];
            var lineTotal = product.Price * item.Quantity;

            product.StockQuantity -= item.Quantity;
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ProductStockCode = product.StockCode,
                Quantity = item.Quantity,
                UnitPrice = product.Price,
                LineTotal = lineTotal
            });
            order.TotalAmount += lineTotal;
        }

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        productService.ClearProductCache();

        return ServiceResult<OrderDetailDto>.Success(MapOrderDetail(order));
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetOrdersAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAtUtc)
            .Select(order => new OrderSummaryDto(
                order.Id,
                order.CustomerName,
                order.CreatedAtUtc,
                order.TotalAmount,
                order.Items.Sum(item => item.Quantity)))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderDetailDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Where(order => order.Id == id)
            .Select(order => new OrderDetailDto(
                order.Id,
                order.CustomerName,
                order.CreatedAtUtc,
                order.TotalAmount,
                order.Items
                    .OrderBy(item => item.ProductName)
                    .Select(item => new OrderItemDto(
                        item.ProductId,
                        item.ProductStockCode,
                        item.ProductName,
                        item.Quantity,
                        item.UnitPrice,
                        item.LineTotal))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private static OrderDetailDto MapOrderDetail(Order order)
    {
        return new OrderDetailDto(
            order.Id,
            order.CustomerName,
            order.CreatedAtUtc,
            order.TotalAmount,
            order.Items
                .OrderBy(item => item.ProductName)
                .Select(item => new OrderItemDto(
                    item.ProductId,
                    item.ProductStockCode,
                    item.ProductName,
                    item.Quantity,
                    item.UnitPrice,
                    item.LineTotal))
                .ToList());
    }
}
