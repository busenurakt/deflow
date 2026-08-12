using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Required]
    [MaxLength(160)]
    public string ProductName { get; set; } = string.Empty;

    [Required]
    [MaxLength(40)]
    public string ProductStockCode { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}
