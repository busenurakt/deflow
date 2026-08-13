using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(product => product.StockCode).IsUnique();
            entity.Property(product => product.Name).HasMaxLength(160).IsRequired();
            entity.Property(product => product.StockCode).HasMaxLength(40).IsRequired();
            entity.Property(product => product.Category).HasMaxLength(80).IsRequired();
            entity.Property(product => product.Price).HasColumnType("decimal(18,2)");
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Products_Price_NonNegative", "Price >= 0");
                table.HasCheckConstraint("CK_Products_Stock_NonNegative", "StockQuantity >= 0");
            });
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(order => order.CustomerName).HasMaxLength(160).IsRequired();
            entity.Property(order => order.Status).HasMaxLength(40).IsRequired();
            entity.Property(order => order.TotalAmount).HasColumnType("decimal(18,2)");
            entity.HasMany(order => order.Items)
                .WithOne(item => item.Order)
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(item => item.ProductName).HasMaxLength(160).IsRequired();
            entity.Property(item => item.ProductStockCode).HasMaxLength(40).IsRequired();
            entity.Property(item => item.UnitPrice).HasColumnType("decimal(18,2)");
            entity.Property(item => item.LineTotal).HasColumnType("decimal(18,2)");
            entity.ToTable(table => table.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "Quantity > 0"));
        });

    }
}
