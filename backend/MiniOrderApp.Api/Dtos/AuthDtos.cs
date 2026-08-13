using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Dtos;

public class LoginRequest
{
    [Required]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

public record UserDto(int Id, string Username, string DisplayName, string Role);

public record LoginResponse(string Token, UserDto User);
