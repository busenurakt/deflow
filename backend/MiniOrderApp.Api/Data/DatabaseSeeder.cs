using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Models;
using MiniOrderApp.Api.Services;

namespace MiniOrderApp.Api.Data;

public static class DatabaseSeeder
{
    public static async Task SeedProductsAsync(AppDbContext dbContext, bool includeDemoData = true, CancellationToken cancellationToken = default)
    {
        if (!includeDemoData)
        {
            return;
        }

        var company = await dbContext.Companies.SingleOrDefaultAsync(item => item.Slug == "deposystem-demo", cancellationToken);
        if (company is null)
        {
            company = new Company { Name = "deposystem", Slug = "deposystem-demo" };
            dbContext.Companies.Add(company);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var settings = await dbContext.AppSettings
            .OrderBy(item => item.Id)
            .FirstOrDefaultAsync(item => item.CompanyId == company.Id, cancellationToken);
        if (settings is null)
        {
            dbContext.AppSettings.Add(new AppSettings { CompanyId = company.Id });
        }
        else if (settings.CompanyName == "Mini Order App")
        {
            settings.CompanyName = "deposystem";
        }

        if (!await dbContext.AppUsers.AnyAsync(user => user.CompanyId == company.Id, cancellationToken))
        {
            dbContext.AppUsers.AddRange(
                new AppUser { CompanyId = company.Id, Username = "admin", DisplayName = "Admin Kullanıcı", Role = UserRoles.Admin, PasswordHash = AuthService.HashPassword("Admin123!") },
                new AppUser { CompanyId = company.Id, Username = "satis", DisplayName = "Satış Kullanıcısı", Role = UserRoles.Sales, PasswordHash = AuthService.HashPassword("Satis123!") },
                new AppUser { CompanyId = company.Id, Username = "depo", DisplayName = "Depo Kullanıcısı", Role = UserRoles.Warehouse, PasswordHash = AuthService.HashPassword("Depo123!") });
        }

        if (!await dbContext.Customers.AnyAsync(customer => customer.CompanyId == company.Id, cancellationToken))
        {
            dbContext.Customers.AddRange(
                new Customer { CompanyId = company.Id, Name = "Example Customer", Phone = "+90 555 010 1010", Email = "example@customer.com", Address = "İstanbul", TaxNumber = "1111111111" },
                new Customer { CompanyId = company.Id, Name = "Kurumsal Müşteri", Phone = "+90 212 000 0000", Email = "kurumsal@example.com", Address = "Ankara", TaxNumber = "2222222222" },
                new Customer { CompanyId = company.Id, Name = "Perakende Müşteri", Phone = "+90 555 020 2020", Email = "perakende@example.com", Address = "İzmir", TaxNumber = "3333333333" });
        }

        if (await dbContext.Products.AnyAsync(product => product.CompanyId == company.Id, cancellationToken))
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        dbContext.Products.AddRange(
            new Product { CompanyId = company.Id, StockCode = "KB-100", Name = "Mechanical Keyboard", Category = "Çevre Birimi", Price = 2450m, StockQuantity = 12 },
            new Product { CompanyId = company.Id, StockCode = "MS-200", Name = "Wireless Mouse", Category = "Çevre Birimi", Price = 780m, StockQuantity = 30 },
            new Product { CompanyId = company.Id, StockCode = "MN-300", Name = "27 Inch Monitor", Category = "Ekran", Price = 6200m, StockQuantity = 8 },
            new Product { CompanyId = company.Id, StockCode = "HD-400", Name = "USB-C Hub", Category = "Aksesuar", Price = 1150m, StockQuantity = 20 },
            new Product { CompanyId = company.Id, StockCode = "HS-500", Name = "Noise Cancelling Headset", Category = "Ses", Price = 3150m, StockQuantity = 10 });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
