using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Services;
using Xunit;

namespace MiniOrderApp.Tests;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateOrder_WhenStockIsInsufficient_DoesNotCreateOrderOrReduceStock()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var service = fixture.CreateOrderService();

        var result = await service.CreateOrderAsync(
            new CreateOrderRequest
            {
                CustomerName = "Test Customer",
                Items = [new CreateOrderItemRequest { ProductId = 1, Quantity = 99 }]
            },
            CancellationToken.None);

        var product = await fixture.DbContext.Products.SingleAsync(product => product.Id == 1);
        var ordersCount = await fixture.DbContext.Orders.CountAsync();

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, result.ErrorType);
        Assert.Equal(12, product.StockQuantity);
        Assert.Equal(0, ordersCount);
    }

    [Fact]
    public async Task CreateOrder_WhenStockIsAvailable_CreatesOrderAndReducesStock()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var service = fixture.CreateOrderService();

        var result = await service.CreateOrderAsync(
            new CreateOrderRequest
            {
                CustomerName = "Example Customer",
                Items =
                [
                    new CreateOrderItemRequest { ProductId = 1, Quantity = 2 },
                    new CreateOrderItemRequest { ProductId = 2, Quantity = 4 }
                ]
            },
            CancellationToken.None);

        var keyboard = await fixture.DbContext.Products.SingleAsync(product => product.Id == 1);
        var mouse = await fixture.DbContext.Products.SingleAsync(product => product.Id == 2);
        var order = await fixture.DbContext.Orders.Include(order => order.Items).SingleAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(10, keyboard.StockQuantity);
        Assert.Equal(26, mouse.StockQuantity);
        Assert.Equal(8020m, order.TotalAmount);
        Assert.Equal(2450m, order.Items.Single(item => item.ProductId == 1).UnitPrice);
        Assert.Equal(2, order.Items.Count);
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly MemoryCache _cache = new(new MemoryCacheOptions());

        private TestFixture(SqliteConnection connection, AppDbContext dbContext)
        {
            _connection = connection;
            DbContext = dbContext;
        }

        public AppDbContext DbContext { get; }

        public static async Task<TestFixture> CreateAsync()
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            var dbContext = new AppDbContext(options);
            await dbContext.Database.EnsureCreatedAsync();
            await DatabaseSeeder.SeedProductsAsync(dbContext);

            return new TestFixture(connection, dbContext);
        }

        public OrderService CreateOrderService()
        {
            var productService = new ProductService(DbContext, _cache);
            return new OrderService(DbContext, productService);
        }

        public async ValueTask DisposeAsync()
        {
            await DbContext.DisposeAsync();
            await _connection.DisposeAsync();
            _cache.Dispose();
        }
    }
}
