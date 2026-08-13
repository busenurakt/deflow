using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IAuthService
{
    Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<LoginResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<UserDto?> GetCurrentUserAsync(HttpRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<UserDto>> RequireRoleAsync(HttpRequest request, string[] roles, CancellationToken cancellationToken);
}
