using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Dtos;

public record AuditLogDto(
    int Id,
    DateTime CreatedAtUtc,
    string Action,
    string EntityName,
    string EntityId,
    string Actor,
    string Detail);

public record AppSettingsDto(
    string CompanyName,
    string CurrencyCode,
    decimal TaxRate,
    int LowStockThreshold);

public record AdminUserDto(
    int Id,
    string Username,
    string DisplayName,
    string Role);

public class CreateUserRequest
{
    [Required]
    [MinLength(3)]
    [MaxLength(80)]
    public string Username { get; init; } = string.Empty;

    [Required]
    [MinLength(6)]
    [MaxLength(80)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [MinLength(2)]
    [MaxLength(160)]
    public string DisplayName { get; init; } = string.Empty;

    [Required]
    [MaxLength(40)]
    public string Role { get; init; } = string.Empty;
}

public class UpdateUserRequest
{
    [Required]
    [MinLength(2)]
    [MaxLength(160)]
    public string DisplayName { get; init; } = string.Empty;

    [Required]
    [MaxLength(40)]
    public string Role { get; init; } = string.Empty;

    [MaxLength(80)]
    public string? Password { get; init; }
}

public record BackupDto(
    DateTime ExportedAtUtc,
    IReadOnlyList<ProductDto> Products,
    IReadOnlyList<CustomerDto> Customers,
    IReadOnlyList<OrderSummaryDto> Orders,
    AppSettingsDto Settings);
