using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Models;

public class Company
{
    public int Id { get; set; }

    [Required]
    [MaxLength(160)]
    public string Name { get; set; } = "deflow";

    [Required]
    [MaxLength(80)]
    public string Slug { get; set; } = "deflow";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
