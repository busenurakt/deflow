using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Data;

public static class DatabaseSeeder
{
    public static async Task SeedProductsAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Products.AnyAsync(cancellationToken))
        {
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
