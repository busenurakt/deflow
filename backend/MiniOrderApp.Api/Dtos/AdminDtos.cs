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

public record BackupDto(
    DateTime ExportedAtUtc,
    IReadOnlyList<ProductDto> Products,
    IReadOnlyList<CustomerDto> Customers,
    IReadOnlyList<OrderSummaryDto> Orders,
    AppSettingsDto Settings);
