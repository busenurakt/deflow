using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MiniOrderApp.Api.Data;

#nullable disable

namespace MiniOrderApp.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20260813000000_AddOperationsFeatures")]
public partial class AddOperationsFeatures : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Category",
            table: "Products",
            type: "TEXT",
            maxLength: 80,
            nullable: false,
            defaultValue: "Genel");

        migrationBuilder.AddColumn<string>(
            name: "Status",
            table: "Orders",
            type: "TEXT",
            maxLength: 40,
            nullable: false,
            defaultValue: "Hazırlanıyor");

        migrationBuilder.Sql("UPDATE Products SET Category = 'Çevre Birimi' WHERE StockCode IN ('KB-100', 'MS-200')");
        migrationBuilder.Sql("UPDATE Products SET Category = 'Ekran' WHERE StockCode = 'MN-300'");
        migrationBuilder.Sql("UPDATE Products SET Category = 'Aksesuar' WHERE StockCode = 'HD-400'");
        migrationBuilder.Sql("UPDATE Products SET Category = 'Ses' WHERE StockCode = 'HS-500'");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Category",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "Orders");
    }
}
