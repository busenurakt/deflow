using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using MiniOrderApp.Api.Data;

#nullable disable

namespace MiniOrderApp.Api.Migrations;

[DbContext(typeof(AppDbContext))]
partial class AppDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "8.0.11");

        modelBuilder.Entity("MiniOrderApp.Api.Models.Order", entity =>
        {
            entity.Property<int>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("INTEGER");

            entity.Property<DateTime>("CreatedAtUtc")
                .HasColumnType("TEXT");

            entity.Property<string>("CustomerName")
                .IsRequired()
                .HasMaxLength(160)
                .HasColumnType("TEXT");

            entity.Property<string>("Status")
                .IsRequired()
                .HasMaxLength(40)
                .HasColumnType("TEXT");

            entity.Property<decimal>("TotalAmount")
                .HasColumnType("decimal(18,2)");

            entity.HasKey("Id");
            entity.ToTable("Orders");
        });

        modelBuilder.Entity("MiniOrderApp.Api.Models.OrderItem", entity =>
        {
            entity.Property<int>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("INTEGER");

            entity.Property<decimal>("LineTotal")
                .HasColumnType("decimal(18,2)");

            entity.Property<int>("OrderId")
                .HasColumnType("INTEGER");

            entity.Property<int>("ProductId")
                .HasColumnType("INTEGER");

            entity.Property<string>("ProductName")
                .IsRequired()
                .HasMaxLength(160)
                .HasColumnType("TEXT");

            entity.Property<string>("ProductStockCode")
                .IsRequired()
                .HasMaxLength(40)
                .HasColumnType("TEXT");

            entity.Property<int>("Quantity")
                .HasColumnType("INTEGER");

            entity.Property<decimal>("UnitPrice")
                .HasColumnType("decimal(18,2)");

            entity.HasKey("Id");
            entity.HasIndex("OrderId");
            entity.HasIndex("ProductId");
            entity.ToTable("OrderItems", table => table.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "Quantity > 0"));
        });

        modelBuilder.Entity("MiniOrderApp.Api.Models.Product", entity =>
        {
            entity.Property<int>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("INTEGER");

            entity.Property<string>("Category")
                .IsRequired()
                .HasMaxLength(80)
                .HasColumnType("TEXT");

            entity.Property<string>("Name")
                .IsRequired()
                .HasMaxLength(160)
                .HasColumnType("TEXT");

            entity.Property<decimal>("Price")
                .HasColumnType("decimal(18,2)");

            entity.Property<string>("StockCode")
                .IsRequired()
                .HasMaxLength(40)
                .HasColumnType("TEXT");

            entity.Property<int>("StockQuantity")
                .HasColumnType("INTEGER");

            entity.HasKey("Id");
            entity.HasIndex("StockCode").IsUnique();
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_Price_NonNegative", "Price >= 0");
                table.HasCheckConstraint("CK_Products_Stock_NonNegative", "StockQuantity >= 0");
            });

        });

        modelBuilder.Entity("MiniOrderApp.Api.Models.OrderItem", entity =>
        {
            entity.HasOne("MiniOrderApp.Api.Models.Order", "Order")
                .WithMany("Items")
                .HasForeignKey("OrderId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            entity.HasOne("MiniOrderApp.Api.Models.Product", "Product")
                .WithMany()
                .HasForeignKey("ProductId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            entity.Navigation("Order");
            entity.Navigation("Product");
        });

        modelBuilder.Entity("MiniOrderApp.Api.Models.Order", entity =>
        {
            entity.Navigation("Items");
        });
    }
}
