using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Services;

public class AdminService(AppDbContext dbContext, IAuditService auditService) : IAdminService
{
    public async Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(int companyId, CancellationToken cancellationToken)
    {
        return await dbContext.AuditLogs
            .AsNoTracking()
            .Where(log => log.CompanyId == companyId)
            .OrderByDescending(log => log.CreatedAtUtc)
            .Take(100)
            .Select(log => new AuditLogDto(log.Id, log.CreatedAtUtc, log.Action, log.EntityName, log.EntityId, log.Actor, log.Detail))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(int companyId, CancellationToken cancellationToken)
    {
        return await dbContext.AppUsers
            .AsNoTracking()
            .Where(user => user.CompanyId == companyId)
            .OrderBy(user => user.DisplayName)
            .Select(user => new AdminUserDto(user.Id, user.Username, user.DisplayName, user.Role))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<AdminUserDto>> CreateUserAsync(int companyId, CreateUserRequest request, string actor, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        if (!UserRoles.All.Contains(request.Role))
        {
            return ServiceResult<AdminUserDto>.Failure("Invalid role.", ServiceErrorType.Validation);
        }

        if (await dbContext.AppUsers.AnyAsync(user => user.CompanyId == companyId && user.Username.ToLower() == username, cancellationToken))
        {
            return ServiceResult<AdminUserDto>.Failure("Username already exists.", ServiceErrorType.Conflict);
        }

        var user = new AppUser
        {
            CompanyId = companyId,
            Username = username,
            DisplayName = request.DisplayName.Trim(),
            Role = request.Role,
            PasswordHash = AuthService.HashPassword(request.Password)
        };

        dbContext.AppUsers.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "UserCreated", "User", user.Id.ToString(), actor, $"{user.Username} ({user.Role})", cancellationToken);

        return ServiceResult<AdminUserDto>.Success(MapUser(user));
    }

    public async Task<ServiceResult<AdminUserDto>> UpdateUserAsync(int companyId, int id, UpdateUserRequest request, string actor, CancellationToken cancellationToken)
    {
        if (!UserRoles.All.Contains(request.Role))
        {
            return ServiceResult<AdminUserDto>.Failure("Invalid role.", ServiceErrorType.Validation);
        }

        var user = await dbContext.AppUsers.SingleOrDefaultAsync(user => user.CompanyId == companyId && user.Id == id, cancellationToken);
        if (user is null)
        {
            return ServiceResult<AdminUserDto>.Failure("User not found.", ServiceErrorType.NotFound);
        }

        if (user.Role == UserRoles.Admin && request.Role != UserRoles.Admin)
        {
            var adminCount = await dbContext.AppUsers.CountAsync(item => item.CompanyId == companyId && item.Role == UserRoles.Admin, cancellationToken);
            if (adminCount <= 1)
            {
                return ServiceResult<AdminUserDto>.Failure("At least one admin user must remain.", ServiceErrorType.Conflict);
            }
        }

        user.DisplayName = request.DisplayName.Trim();
        user.Role = request.Role;
        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.PasswordHash = AuthService.HashPassword(request.Password);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "UserUpdated", "User", user.Id.ToString(), actor, $"{user.Username} ({user.Role})", cancellationToken);

        return ServiceResult<AdminUserDto>.Success(MapUser(user));
    }

    public async Task<ServiceResult<bool>> DeleteUserAsync(int companyId, int id, int currentUserId, string actor, CancellationToken cancellationToken)
    {
        if (id == currentUserId)
        {
            return ServiceResult<bool>.Failure("You cannot delete your own active session user.", ServiceErrorType.Conflict);
        }

        var user = await dbContext.AppUsers.SingleOrDefaultAsync(user => user.CompanyId == companyId && user.Id == id, cancellationToken);
        if (user is null)
        {
            return ServiceResult<bool>.Failure("User not found.", ServiceErrorType.NotFound);
        }

        if (user.Role == UserRoles.Admin)
        {
            var adminCount = await dbContext.AppUsers.CountAsync(item => item.CompanyId == companyId && item.Role == UserRoles.Admin, cancellationToken);
            if (adminCount <= 1)
            {
                return ServiceResult<bool>.Failure("At least one admin user must remain.", ServiceErrorType.Conflict);
            }
        }

        dbContext.AppUsers.Remove(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "UserDeleted", "User", id.ToString(), actor, user.Username, cancellationToken);

        return ServiceResult<bool>.Success(true);
    }

    public async Task<AppSettingsDto> GetSettingsAsync(int companyId, CancellationToken cancellationToken)
    {
        var settings = await GetOrCreateSettingsAsync(companyId, cancellationToken);
        return MapSettings(settings);
    }

    public async Task<AppSettingsDto> UpdateSettingsAsync(int companyId, AppSettingsDto request, string actor, CancellationToken cancellationToken)
    {
        var settings = await GetOrCreateSettingsAsync(companyId, cancellationToken);
        settings.CompanyName = request.CompanyName.Trim();
        settings.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
        settings.TaxRate = request.TaxRate;
        settings.LowStockThreshold = request.LowStockThreshold;
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(companyId, "SettingsUpdated", "Settings", settings.Id.ToString(), actor, settings.CompanyName, cancellationToken);
        return MapSettings(settings);
    }

    public async Task<BackupDto> CreateBackupAsync(int companyId, CancellationToken cancellationToken)
    {
        var settings = await GetSettingsAsync(companyId, cancellationToken);
        var products = await dbContext.Products.AsNoTracking().Where(product => product.CompanyId == companyId).OrderBy(product => product.Name)
            .Select(product => new ProductDto(product.Id, product.StockCode, product.Name, product.Category, product.Price, product.StockQuantity))
            .ToListAsync(cancellationToken);
        var customers = await dbContext.Customers.AsNoTracking().Where(customer => customer.CompanyId == companyId).OrderBy(customer => customer.Name)
            .Select(customer => new CustomerDto(customer.Id, customer.Name, customer.Phone, customer.Email, customer.Address, customer.TaxNumber))
            .ToListAsync(cancellationToken);
        var orders = await dbContext.Orders.AsNoTracking().Where(order => order.CompanyId == companyId).OrderByDescending(order => order.CreatedAtUtc)
            .Select(order => new OrderSummaryDto(order.Id, order.CustomerId, order.CustomerName, order.CreatedAtUtc, order.Status, order.TotalAmount, order.Items.Sum(item => item.Quantity)))
            .ToListAsync(cancellationToken);

        return new BackupDto(DateTime.UtcNow, products, customers, orders, settings);
    }

    private async Task<AppSettings> GetOrCreateSettingsAsync(int companyId, CancellationToken cancellationToken)
    {
        var settings = await dbContext.AppSettings
            .OrderBy(item => item.Id)
            .FirstOrDefaultAsync(item => item.CompanyId == companyId, cancellationToken);
        if (settings is not null) return settings;

        settings = new AppSettings { CompanyId = companyId };
        dbContext.AppSettings.Add(settings);
        await dbContext.SaveChangesAsync(cancellationToken);
        return settings;
    }

    private static AppSettingsDto MapSettings(AppSettings settings)
    {
        return new AppSettingsDto(settings.CompanyName, settings.CurrencyCode, settings.TaxRate, settings.LowStockThreshold);
    }

    private static AdminUserDto MapUser(AppUser user)
    {
        return new AdminUserDto(user.Id, user.Username, user.DisplayName, user.Role);
    }
}
