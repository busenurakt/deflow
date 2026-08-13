namespace MiniOrderApp.Api.Dtos;

public record ProductDto(
    int Id,
    string StockCode,
    string Name,
    string Category,
    decimal Price,
    int StockQuantity);

public class UpdateProductStockRequest
{
    [System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)]
    public int StockQuantity { get; init; }

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MaxLength(160)]
    public string Reason { get; init; } = string.Empty;
}

public class UpsertProductRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MaxLength(40)]
    public string StockCode { get; init; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MaxLength(160)]
    public string Name { get; init; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MaxLength(80)]
    public string Category { get; init; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Range(0, double.MaxValue)]
    public decimal Price { get; init; }

    [System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)]
    public int StockQuantity { get; init; }
}
