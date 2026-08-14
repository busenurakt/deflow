using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;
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
            1,
            new CreateOrderRequest
            {
                CustomerName = "Test Customer",
                Items = [new CreateOrderItemRequest { ProductId = 1, Quantity = 99 }]
            },
            "test-user",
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
            1,
            new CreateOrderRequest
            {
                CustomerName = "Example Customer",
                Items =
                [
                    new CreateOrderItemRequest { ProductId = 1, Quantity = 2 },
                    new CreateOrderItemRequest { ProductId = 2, Quantity = 4 }
                ]
            },
            "test-user",
            CancellationToken.None);

        var keyboard = await fixture.DbContext.Products.SingleAsync(product => product.Id == 1);
        var mouse = await fixture.DbContext.Products.SingleAsync(product => product.Id == 2);
        var order = await fixture.DbContext.Orders.Include(order => order.Items).SingleAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(OrderStatuses.Preparing, order.Status);
        Assert.Equal(10, keyboard.StockQuantity);
        Assert.Equal(26, mouse.StockQuantity);
        Assert.Equal(8020m, order.TotalAmount);
        Assert.Equal(2450m, order.Items.Single(item => item.ProductId == 1).UnitPrice);
        Assert.Equal(2, order.Items.Count);
    }

    [Fact]
    public async Task CancelOrder_WhenOrderIsActive_RestoresStockAndMarksOrderCancelled()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var service = fixture.CreateOrderService();

        var created = await service.CreateOrderAsync(
            1,
            new CreateOrderRequest
            {
                CustomerName = "Example Customer",
                Items = [new CreateOrderItemRequest { ProductId = 1, Quantity = 2 }]
            },
            "test-user",
            CancellationToken.None);

        var cancelled = await service.CancelOrderAsync(1, created.Value!.Id, "test-user", CancellationToken.None);
        var keyboard = await fixture.DbContext.Products.SingleAsync(product => product.Id == 1);

        Assert.True(cancelled.Succeeded);
        Assert.Equal(OrderStatuses.Cancelled, cancelled.Value!.Status);
        Assert.Equal(12, keyboard.StockQuantity);
    }

    [Fact]
    public async Task UpdateProductStock_WhenProductExists_ChangesStockQuantity()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var productService = fixture.CreateProductService();

        var result = await productService.UpdateProductStockAsync(
            1,
            1,
            new UpdateProductStockRequest { StockQuantity = 44, Reason = "Test stock correction" },
            "test-user",
            CancellationToken.None);

        var keyboard = await fixture.DbContext.Products.SingleAsync(product => product.Id == 1);

        Assert.True(result.Succeeded);
        Assert.Equal(44, result.Value!.StockQuantity);
        Assert.Equal(44, keyboard.StockQuantity);
    }

    [Fact]
    public async Task Register_AllowsSameUsernameInDifferentCompanies()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var authService = fixture.CreateAuthService();

        var first = await authService.RegisterAsync(
            new RegisterRequest
            {
                Username = "newuser",
                Password = "Secret123!",
                DisplayName = "New User",
                CompanyName = "New Company",
                Role = UserRoles.Sales
            },
            CancellationToken.None);

        var second = await authService.RegisterAsync(
            new RegisterRequest
            {
                Username = "newuser",
                Password = "Secret123!",
                DisplayName = "New User",
                CompanyName = "Other Company",
                Role = UserRoles.Sales
            },
            CancellationToken.None);

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.NotEqual(first.Value!.User.CompanyId, second.Value!.User.CompanyId);
        Assert.Equal("newuser", first.Value.User.Username);
        Assert.Equal("newuser", second.Value.User.Username);
    }

    [Fact]
    public async Task Login_WhenUsernameExistsInMultipleCompanies_UsesCompanyCode()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var authService = fixture.CreateAuthService();

        await authService.RegisterAsync(
            new RegisterRequest
            {
                Username = "sameuser",
                Password = "Secret123!",
                DisplayName = "First User",
                CompanyName = "First Company"
            },
            CancellationToken.None);

        var second = await authService.RegisterAsync(
            new RegisterRequest
            {
                Username = "sameuser",
                Password = "Secret123!",
                DisplayName = "Second User",
                CompanyName = "Second Company"
            },
            CancellationToken.None);

        var ambiguous = await authService.LoginAsync(
            new LoginRequest { Username = "sameuser", Password = "Secret123!" },
            CancellationToken.None);
        var resolved = await authService.LoginAsync(
            new LoginRequest { Username = "sameuser", Password = "Secret123!", CompanySlug = second.Value!.User.CompanySlug },
            CancellationToken.None);

        Assert.False(ambiguous.Succeeded);
        Assert.True(resolved.Succeeded);
        Assert.Equal(second.Value.User.CompanyId, resolved.Value!.User.CompanyId);
    }

    [Fact]
    public async Task CreateUser_WhenUsernameAlreadyExists_ReturnsConflict()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var adminService = fixture.CreateAdminService();

        var result = await adminService.CreateUserAsync(
            1,
            new CreateUserRequest
            {
                Username = "admin",
                Password = "Secret123!",
                DisplayName = "Duplicate Admin",
                Role = UserRoles.Admin
            },
            "test-admin",
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task Products_AreScopedByCompany()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var productService = fixture.CreateProductService();
        var otherCompany = new Company { Name = "Second Company", Slug = "second-company" };
        fixture.DbContext.Companies.Add(otherCompany);
        await fixture.DbContext.SaveChangesAsync();

        var createResult = await productService.CreateProductAsync(
            otherCompany.Id,
            new UpsertProductRequest
            {
                StockCode = "KB-100",
                Name = "Second Company Keyboard",
                Category = "Office",
                Price = 1000m,
                StockQuantity = 5
            },
            "test-admin",
            CancellationToken.None);

        var firstCompanyProducts = await productService.GetProductsAsync(1, null, null, CancellationToken.None);
        var secondCompanyProducts = await productService.GetProductsAsync(otherCompany.Id, null, null, CancellationToken.None);

        Assert.True(createResult.Succeeded);
        Assert.DoesNotContain(firstCompanyProducts, product => product.Name == "Second Company Keyboard");
        Assert.Single(secondCompanyProducts);
        Assert.Equal("Second Company Keyboard", secondCompanyProducts[0].Name);
    }

    [Fact]
    public async Task DeleteUser_WhenDeletingLastAdmin_ReturnsConflict()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var adminService = fixture.CreateAdminService();

        var result = await adminService.DeleteUserAsync(1, 1, currentUserId: 99, "test-admin", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, result.ErrorType);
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
            dbContext.AppUsers.Add(new AppUser
            {
                CompanyId = 1,
                Username = "admin",
                DisplayName = "Test Admin",
                Role = UserRoles.Admin,
                PasswordHash = AuthService.HashPassword("TestPassword!42")
            });
            await dbContext.SaveChangesAsync();

            return new TestFixture(connection, dbContext);
        }

        public OrderService CreateOrderService()
        {
            var productService = CreateProductService();
            return new OrderService(DbContext, productService, CreateAuditService());
        }

        public ProductService CreateProductService()
        {
            return new ProductService(DbContext, _cache, CreateAuditService());
        }

        public AuditService CreateAuditService()
        {
            return new AuditService(DbContext);
        }

        public AuthService CreateAuthService()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Auth:TokenSigningKey"] = "test-token-signing-key"
                })
                .Build();

            return new AuthService(DbContext, configuration);
        }

        public AdminService CreateAdminService()
        {
            return new AdminService(DbContext, CreateAuditService());
        }

        public async ValueTask DisposeAsync()
        {
            await DbContext.DisposeAsync();
            await _connection.DisposeAsync();
            _cache.Dispose();
        }
    }
}
