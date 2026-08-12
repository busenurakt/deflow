namespace MiniOrderApp.Api.Dtos;

public record ProductDto(
    int Id,
    string StockCode,
    string Name,
    decimal Price,
    int StockQuantity);
