using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Models;

public class Customer
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    [Required]
    [MaxLength(160)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(160)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(240)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(80)]
    public string TaxNumber { get; set; } = string.Empty;
}
