using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Services;

public class AdminService(AppDbContext dbContext, IAuditService auditService) : IAdminService
{
    public async Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(CancellationToken cancellationToken)
    {
        return await dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(log => log.CreatedAtUtc)
            .Take(100)
            .Select(log => new AuditLogDto(log.Id, log.CreatedAtUtc, log.Action, log.EntityName, log.EntityId, log.Actor, log.Detail))
            .ToListAsync(cancellationToken);
    }

    public async Task<AppSettingsDto> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await GetOrCreateSettingsAsync(cancellationToken);
        return MapSettings(settings);
    }

    public async Task<AppSettingsDto> UpdateSettingsAsync(AppSettingsDto request, string actor, CancellationToken cancellationToken)
    {
        var settings = await GetOrCreateSettingsAsync(cancellationToken);
        settings.CompanyName = request.CompanyName.Trim();
        settings.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
        settings.TaxRate = request.TaxRate;
        settings.LowStockThreshold = request.LowStockThreshold;
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("SettingsUpdated", "Settings", settings.Id.ToString(), actor, settings.CompanyName, cancellationToken);
        return MapSettings(settings);
    }

    public async Task<BackupDto> CreateBackupAsync(CancellationToken cancellationToken)
    {
        var settings = await GetSettingsAsync(cancellationToken);
        var products = await dbContext.Products.AsNoTracking().OrderBy(product => product.Name)
            .Select(product => new ProductDto(product.Id, product.StockCode, product.Name, product.Category, product.Price, product.StockQuantity))
            .ToListAsync(cancellationToken);
        var customers = await dbContext.Customers.AsNoTracking().OrderBy(customer => customer.Name)
            .Select(customer => new CustomerDto(customer.Id, customer.Name, customer.Phone, customer.Email, customer.Address, customer.TaxNumber))
            .ToListAsync(cancellationToken);
        var orders = await dbContext.Orders.AsNoTracking().OrderByDescending(order => order.CreatedAtUtc)
            .Select(order => new OrderSummaryDto(order.Id, order.CustomerId, order.CustomerName, order.CreatedAtUtc, order.Status, order.TotalAmount, order.Items.Sum(item => item.Quantity)))
            .ToListAsync(cancellationToken);

        return new BackupDto(DateTime.UtcNow, products, customers, orders, settings);
    }

    private async Task<AppSettings> GetOrCreateSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await dbContext.AppSettings.OrderBy(item => item.Id).FirstOrDefaultAsync(cancellationToken);
        if (settings is not null) return settings;

        settings = new AppSettings();
        dbContext.AppSettings.Add(settings);
        await dbContext.SaveChangesAsync(cancellationToken);
        return settings;
    }

    private static AppSettingsDto MapSettings(AppSettings settings)
    {
        return new AppSettingsDto(settings.CompanyName, settings.CurrencyCode, settings.TaxRate, settings.LowStockThreshold);
    }
}
