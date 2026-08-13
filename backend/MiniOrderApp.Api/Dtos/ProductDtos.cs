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
}
