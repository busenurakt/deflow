using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Models;
using MiniOrderApp.Api.Services;

namespace MiniOrderApp.Api.Data;

public static class DatabaseSeeder
{
    public static async Task SeedProductsAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var settings = await dbContext.AppSettings.OrderBy(item => item.Id).FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            dbContext.AppSettings.Add(new AppSettings());
        }
        else if (settings.CompanyName == "Mini Order App")
        {
            settings.CompanyName = "deposystem";
        }

        if (!await dbContext.AppUsers.AnyAsync(cancellationToken))
        {
            dbContext.AppUsers.AddRange(
                new AppUser { Username = "admin", DisplayName = "Admin Kullanıcı", Role = UserRoles.Admin, PasswordHash = AuthService.HashPassword("Admin123!") },
                new AppUser { Username = "satis", DisplayName = "Satış Kullanıcısı", Role = UserRoles.Sales, PasswordHash = AuthService.HashPassword("Satis123!") },
                new AppUser { Username = "depo", DisplayName = "Depo Kullanıcısı", Role = UserRoles.Warehouse, PasswordHash = AuthService.HashPassword("Depo123!") });
        }

        if (!await dbContext.Customers.AnyAsync(cancellationToken))
        {
            dbContext.Customers.AddRange(
                new Customer { Name = "Example Customer", Phone = "+90 555 010 1010", Email = "example@customer.com", Address = "İstanbul", TaxNumber = "1111111111" },
                new Customer { Name = "Kurumsal Müşteri", Phone = "+90 212 000 0000", Email = "kurumsal@example.com", Address = "Ankara", TaxNumber = "2222222222" },
                new Customer { Name = "Perakende Müşteri", Phone = "+90 555 020 2020", Email = "perakende@example.com", Address = "İzmir", TaxNumber = "3333333333" });
        }

        if (await dbContext.Products.AnyAsync(cancellationToken))
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        dbContext.Products.AddRange(
            new Product { StockCode = "KB-100", Name = "Mechanical Keyboard", Category = "Çevre Birimi", Price = 2450m, StockQuantity = 12 },
            new Product { StockCode = "MS-200", Name = "Wireless Mouse", Category = "Çevre Birimi", Price = 780m, StockQuantity = 30 },
            new Product { StockCode = "MN-300", Name = "27 Inch Monitor", Category = "Ekran", Price = 6200m, StockQuantity = 8 },
            new Product { StockCode = "HD-400", Name = "USB-C Hub", Category = "Aksesuar", Price = 1150m, StockQuantity = 20 },
            new Product { StockCode = "HS-500", Name = "Noise Cancelling Headset", Category = "Ses", Price = 3150m, StockQuantity = 10 });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
