using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();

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
            entity.HasOne(order => order.Customer)
                .WithMany()
                .HasForeignKey(order => order.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);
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

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.Property(customer => customer.Name).HasMaxLength(160).IsRequired();
            entity.Property(customer => customer.Phone).HasMaxLength(80);
            entity.Property(customer => customer.Email).HasMaxLength(160);
            entity.Property(customer => customer.Address).HasMaxLength(240);
            entity.Property(customer => customer.TaxNumber).HasMaxLength(80);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasIndex(user => user.Username).IsUnique();
            entity.Property(user => user.Username).HasMaxLength(80).IsRequired();
            entity.Property(user => user.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(user => user.Role).HasMaxLength(40).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(128).IsRequired();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(log => log.Action).HasMaxLength(120).IsRequired();
            entity.Property(log => log.EntityName).HasMaxLength(80).IsRequired();
            entity.Property(log => log.EntityId).HasMaxLength(40);
            entity.Property(log => log.Actor).HasMaxLength(160).IsRequired();
            entity.Property(log => log.Detail).HasMaxLength(500);
        });

        modelBuilder.Entity<AppSettings>(entity =>
        {
            entity.Property(settings => settings.CompanyName).HasMaxLength(160).IsRequired();
            entity.Property(settings => settings.CurrencyCode).HasMaxLength(8).IsRequired();
            entity.Property(settings => settings.TaxRate).HasColumnType("decimal(5,2)");
        });

    }
}
