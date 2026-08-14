using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Dtos;

public class LoginRequest
{
    [Required]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;

    [MaxLength(80)]
    public string CompanySlug { get; init; } = string.Empty;
}

public class RegisterRequest
{
    [Required]
    [MinLength(3)]
    [MaxLength(80)]
    public string Username { get; init; } = string.Empty;

    [Required]
    [MinLength(6)]
    [MaxLength(80)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [MinLength(2)]
    [MaxLength(160)]
    public string DisplayName { get; init; } = string.Empty;

    [Required]
    [MinLength(2)]
    [MaxLength(160)]
    public string CompanyName { get; init; } = string.Empty;

    [MaxLength(40)]
    public string Role { get; init; } = "Sales";
}

public record UserDto(int Id, int CompanyId, string CompanyName, string CompanySlug, string Username, string DisplayName, string Role);

public record LoginResponse(string Token, UserDto User);
