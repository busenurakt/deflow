using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Models;

public class AppUser
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    [Required]
    [MaxLength(80)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(160)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [MaxLength(40)]
    public string Role { get; set; } = UserRoles.Sales;

    [Required]
    [MaxLength(256)]
    public string PasswordHash { get; set; } = string.Empty;
}
