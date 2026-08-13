using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Services;

public class AuthService(AppDbContext dbContext) : IAuthService
{
    private static readonly ConcurrentDictionary<string, UserDto> Sessions = new();
    private static readonly string[] PublicRoles = [UserRoles.Sales, UserRoles.Warehouse];

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    public async Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var passwordHash = HashPassword(request.Password);

        var user = await dbContext.AppUsers
            .AsNoTracking()
            .SingleOrDefaultAsync(user => user.Username.ToLower() == username && user.PasswordHash == passwordHash, cancellationToken);

        if (user is null)
        {
            return ServiceResult<LoginResponse>.Failure("Invalid username or password.", ServiceErrorType.Validation);
        }

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var userDto = new UserDto(user.Id, user.Username, user.DisplayName, user.Role);
        Sessions[token] = userDto;

        return ServiceResult<LoginResponse>.Success(new LoginResponse(token, userDto));
    }

    public async Task<ServiceResult<LoginResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        if (await dbContext.AppUsers.AnyAsync(user => user.Username.ToLower() == username, cancellationToken))
        {
            return ServiceResult<LoginResponse>.Failure("Username already exists.", ServiceErrorType.Conflict);
        }

        var role = PublicRoles.Contains(request.Role) ? request.Role : UserRoles.Sales;
        var user = new AppUser
        {
            Username = username,
            DisplayName = request.DisplayName.Trim(),
            Role = role,
            PasswordHash = HashPassword(request.Password)
        };

        dbContext.AppUsers.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var userDto = new UserDto(user.Id, user.Username, user.DisplayName, user.Role);
        Sessions[token] = userDto;

        return ServiceResult<LoginResponse>.Success(new LoginResponse(token, userDto));
    }

    public Task<UserDto?> GetCurrentUserAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var header = request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? header["Bearer ".Length..]
            : string.Empty;

        Sessions.TryGetValue(token, out var user);
        return Task.FromResult(user);
    }

    public async Task<ServiceResult<UserDto>> RequireRoleAsync(HttpRequest request, string[] roles, CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(request, cancellationToken);
        if (user is null)
        {
            return ServiceResult<UserDto>.Failure("Authentication required.", ServiceErrorType.Unauthorized);
        }

        if (!roles.Contains(user.Role))
        {
            return ServiceResult<UserDto>.Failure("You are not allowed to perform this action.", ServiceErrorType.Forbidden);
        }

        return ServiceResult<UserDto>.Success(user);
    }
}
