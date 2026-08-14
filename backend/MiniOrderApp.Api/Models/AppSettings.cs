using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Models;

public class AppSettings
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    [Required]
    [MaxLength(160)]
    public string CompanyName { get; set; } = "deposystem";

    [Required]
    [MaxLength(8)]
    public string CurrencyCode { get; set; } = "TRY";

    public decimal TaxRate { get; set; } = 20m;

    public int LowStockThreshold { get; set; } = 10;
}
