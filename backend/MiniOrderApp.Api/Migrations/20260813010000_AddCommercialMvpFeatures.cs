using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Services;

#nullable disable

namespace MiniOrderApp.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20260813010000_AddCommercialMvpFeatures")]
public partial class AddCommercialMvpFeatures : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AppSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                CompanyName = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                TaxRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                LowStockThreshold = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AppSettings", x => x.Id));

        migrationBuilder.CreateTable(
            name: "AppUsers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                Username = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                DisplayName = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                Role = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                PasswordHash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AppUsers", x => x.Id));

        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Action = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                EntityName = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                EntityId = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                Actor = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                Detail = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AuditLogs", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Customers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                Phone = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                Address = table.Column<string>(type: "TEXT", maxLength: 240, nullable: false),
                TaxNumber = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Customers", x => x.Id));

        migrationBuilder.AddColumn<int>(
            name: "CustomerId",
            table: "Orders",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.CreateIndex(name: "IX_AppUsers_Username", table: "AppUsers", column: "Username", unique: true);
        migrationBuilder.CreateIndex(name: "IX_Orders_CustomerId", table: "Orders", column: "CustomerId");

        migrationBuilder.Sql("INSERT INTO AppSettings (CompanyName, CurrencyCode, TaxRate, LowStockThreshold) VALUES ('Mini Order App', 'TRY', 20, 10);");
        migrationBuilder.Sql($"INSERT INTO AppUsers (Username, DisplayName, Role, PasswordHash) VALUES ('admin', 'Admin Kullanıcı', 'Admin', '{AuthService.HashPassword("Admin123!")}');");
        migrationBuilder.Sql($"INSERT INTO AppUsers (Username, DisplayName, Role, PasswordHash) VALUES ('satis', 'Satış Kullanıcısı', 'Sales', '{AuthService.HashPassword("Satis123!")}');");
        migrationBuilder.Sql($"INSERT INTO AppUsers (Username, DisplayName, Role, PasswordHash) VALUES ('depo', 'Depo Kullanıcısı', 'Warehouse', '{AuthService.HashPassword("Depo123!")}');");
        migrationBuilder.Sql("INSERT INTO Customers (Name, Phone, Email, Address, TaxNumber) VALUES ('Example Customer', '+90 555 010 1010', 'example@customer.com', 'İstanbul', '1111111111');");
        migrationBuilder.Sql("INSERT INTO Customers (Name, Phone, Email, Address, TaxNumber) VALUES ('Kurumsal Müşteri', '+90 212 000 0000', 'kurumsal@example.com', 'Ankara', '2222222222');");
        migrationBuilder.Sql("INSERT INTO Customers (Name, Phone, Email, Address, TaxNumber) VALUES ('Perakende Müşteri', '+90 555 020 2020', 'perakende@example.com', 'İzmir', '3333333333');");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AppSettings");
        migrationBuilder.DropTable(name: "AppUsers");
        migrationBuilder.DropTable(name: "AuditLogs");
        migrationBuilder.DropTable(name: "Customers");
        migrationBuilder.DropIndex(name: "IX_Orders_CustomerId", table: "Orders");
        migrationBuilder.DropColumn(name: "CustomerId", table: "Orders");
    }
}
