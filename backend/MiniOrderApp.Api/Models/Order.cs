using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Models;

public class Order
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    [Required]
    [MaxLength(160)]
    public string CustomerName { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    [Required]
    [MaxLength(40)]
    public string Status { get; set; } = "Hazırlanıyor";

    public decimal TotalAmount { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
