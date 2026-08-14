using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Services;

public class OrderService(
    AppDbContext dbContext,
    IProductService productService,
    IAuditService auditService) : IOrderService
{
    public async Task<ServiceResult<OrderDetailDto>> CreateOrderAsync(
        int companyId,
        CreateOrderRequest request,
        string actor,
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
            .Where(product => product.CompanyId == companyId && productIds.Contains(product.Id))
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

        string customerName = request.CustomerName.Trim();
        if (request.CustomerId.HasValue)
        {
            var customer = await dbContext.Customers
                .AsNoTracking()
                .SingleOrDefaultAsync(customer => customer.CompanyId == companyId && customer.Id == request.CustomerId.Value, cancellationToken);
            if (customer is null)
            {
                return ServiceResult<OrderDetailDto>.Failure("Customer not found.", ServiceErrorType.NotFound);
            }

            customerName = customer.Name;
        }

        var order = new Order
        {
            CompanyId = companyId,
            CustomerId = request.CustomerId,
            CustomerName = customerName,
            CreatedAtUtc = DateTime.UtcNow,
            Status = OrderStatuses.Preparing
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
        await auditService.LogAsync(companyId, "OrderCreated", "Order", order.Id.ToString(), actor, order.CustomerName, cancellationToken);

        return ServiceResult<OrderDetailDto>.Success(MapOrderDetail(order));
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetOrdersAsync(int companyId, string? status, DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        var query = dbContext.Orders.AsNoTracking().Where(order => order.CompanyId == companyId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToLowerInvariant();
            query = query.Where(order => order.Status.ToLower() == normalizedStatus);
        }

        if (from.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Utc);
            query = query.Where(order => order.CreatedAtUtc >= fromUtc);
        }

        if (to.HasValue)
        {
            var toUtc = DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(order => order.CreatedAtUtc < toUtc);
        }

        return await query
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAtUtc)
            .Select(order => new OrderSummaryDto(
                order.Id,
                order.CustomerId,
                order.CustomerName,
                order.CreatedAtUtc,
                order.Status,
                order.TotalAmount,
                order.Items.Sum(item => item.Quantity)))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderDetailDto?> GetOrderByIdAsync(int companyId, int id, CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Where(order => order.CompanyId == companyId && order.Id == id)
            .Select(order => new OrderDetailDto(
                order.Id,
                order.CustomerId,
                order.CustomerName,
                order.CreatedAtUtc,
                order.Status,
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

    public async Task<ServiceResult<OrderDetailDto>> UpdateOrderStatusAsync(
        int companyId,
        int id,
        UpdateOrderStatusRequest request,
        string actor,
        CancellationToken cancellationToken)
    {
        var requestedStatus = request.Status.Trim();
        if (!OrderStatuses.All.Contains(requestedStatus))
        {
            return ServiceResult<OrderDetailDto>.Failure("Invalid order status.", ServiceErrorType.Validation);
        }

        var order = await dbContext.Orders
            .Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.CompanyId == companyId && order.Id == id, cancellationToken);

        if (order is null)
        {
            return ServiceResult<OrderDetailDto>.Failure("Order not found.", ServiceErrorType.NotFound);
        }

        if (order.Status == requestedStatus)
        {
            return ServiceResult<OrderDetailDto>.Success(MapOrderDetail(order));
        }

        if (requestedStatus == OrderStatuses.Cancelled)
        {
            return await CancelOrderAsync(companyId, id, actor, cancellationToken);
        }

        if (order.Status == OrderStatuses.Cancelled)
        {
            return ServiceResult<OrderDetailDto>.Failure("Cancelled orders cannot be re-opened.", ServiceErrorType.Conflict);
        }

        order.Status = requestedStatus;
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "OrderStatusUpdated", "Order", order.Id.ToString(), actor, requestedStatus, cancellationToken);

        return ServiceResult<OrderDetailDto>.Success(MapOrderDetail(order));
    }

    public async Task<ServiceResult<OrderDetailDto>> CancelOrderAsync(int companyId, int id, string actor, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var order = await dbContext.Orders
            .Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.CompanyId == companyId && order.Id == id, cancellationToken);

        if (order is null)
        {
            return ServiceResult<OrderDetailDto>.Failure("Order not found.", ServiceErrorType.NotFound);
        }

        if (order.Status == OrderStatuses.Cancelled)
        {
            return ServiceResult<OrderDetailDto>.Success(MapOrderDetail(order));
        }

        var productIds = order.Items.Select(item => item.ProductId).ToList();
        var products = await dbContext.Products
            .Where(product => product.CompanyId == companyId && productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        foreach (var item in order.Items)
        {
            if (products.TryGetValue(item.ProductId, out var product))
            {
                product.StockQuantity += item.Quantity;
            }
        }

        order.Status = OrderStatuses.Cancelled;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        productService.ClearProductCache();
        await auditService.LogAsync(companyId, "OrderCancelled", "Order", order.Id.ToString(), actor, order.CustomerName, cancellationToken);

        return ServiceResult<OrderDetailDto>.Success(MapOrderDetail(order));
    }

    public async Task<ServiceResult<bool>> DeleteOrderAsync(int companyId, int id, string actor, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var order = await dbContext.Orders
            .Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.CompanyId == companyId && order.Id == id, cancellationToken);

        if (order is null)
        {
            return ServiceResult<bool>.Failure("Order not found.", ServiceErrorType.NotFound);
        }

        if (order.Status != OrderStatuses.Cancelled)
        {
            var productIds = order.Items.Select(item => item.ProductId).ToList();
            var products = await dbContext.Products
                .Where(product => product.CompanyId == companyId && productIds.Contains(product.Id))
                .ToDictionaryAsync(product => product.Id, cancellationToken);

            foreach (var item in order.Items)
            {
                if (products.TryGetValue(item.ProductId, out var product))
                {
                    product.StockQuantity += item.Quantity;
                }
            }
        }

        dbContext.Orders.Remove(order);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        productService.ClearProductCache();
        await auditService.LogAsync(companyId, "OrderDeleted", "Order", id.ToString(), actor, order.CustomerName, cancellationToken);

        return ServiceResult<bool>.Success(true);
    }

    public async Task<OrderAnalyticsDto> GetAnalyticsAsync(int companyId, CancellationToken cancellationToken)
    {
        var activeOrders = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Where(order => order.CompanyId == companyId && order.Status != OrderStatuses.Cancelled)
            .OrderByDescending(order => order.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var dailySales = activeOrders
            .GroupBy(order => order.CreatedAtUtc.Date)
            .OrderBy(group => group.Key)
            .TakeLast(7)
            .Select(group => new DailySalesDto(
                group.Key.ToString("dd MMM"),
                group.Sum(order => order.TotalAmount),
                group.Count()))
            .ToList();

        var topProducts = activeOrders
            .SelectMany(order => order.Items)
            .GroupBy(item => item.ProductName)
            .Select(group => new TopProductDto(
                group.Key,
                group.Sum(item => item.Quantity),
                group.Sum(item => item.LineTotal)))
            .OrderByDescending(product => product.Quantity)
            .ThenByDescending(product => product.Revenue)
            .Take(5)
            .ToList();

        return new OrderAnalyticsDto(dailySales, topProducts);
    }

    private static OrderDetailDto MapOrderDetail(Order order)
    {
        return new OrderDetailDto(
            order.Id,
            order.CustomerId,
            order.CustomerName,
            order.CreatedAtUtc,
            order.Status,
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
