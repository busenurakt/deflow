using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Models;

public class AuditLog
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(120)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(80)]
    public string EntityName { get; set; } = string.Empty;

    [MaxLength(40)]
    public string EntityId { get; set; } = string.Empty;

    [Required]
    [MaxLength(160)]
    public string Actor { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Detail { get; set; } = string.Empty;
}
