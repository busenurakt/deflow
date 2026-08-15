using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Services;

public class AuthService(AppDbContext dbContext, IConfiguration configuration) : IAuthService
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"PBKDF2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    public async Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var companySlug = NormalizeSlug(request.CompanySlug);

        var users = await dbContext.AppUsers
            .Include(user => user.Company)
            .Where(user => user.Username.ToLower() == username)
            .ToListAsync(cancellationToken);

        AppUser? user;
        if (!string.IsNullOrWhiteSpace(companySlug))
        {
            users = users
                .Where(user => user.Company.Slug == companySlug)
                .ToList();

            user = users.SingleOrDefault();
            if (user is null || !VerifyPassword(request.Password, user.PasswordHash))
            {
                return ServiceResult<LoginResponse>.Failure("Kullanıcı adı, firma kodu veya şifre hatalı.", ServiceErrorType.Validation);
            }
        }
        else
        {
            var matchingUsers = users
                .Where(user => VerifyPassword(request.Password, user.PasswordHash))
                .ToList();

            if (matchingUsers.Count == 0)
            {
                return ServiceResult<LoginResponse>.Failure("Kullanıcı adı veya şifre hatalı.", ServiceErrorType.Validation);
            }

            if (matchingUsers.Count > 1)
            {
                return ServiceResult<LoginResponse>.Failure("Bu kullanıcı adı ve şifre birden fazla firmada var. Firma kodunu girmen gerekiyor.", ServiceErrorType.Validation);
            }

            user = matchingUsers[0];
        }

        if (!user.PasswordHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
        {
            user.PasswordHash = HashPassword(request.Password);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var userDto = new UserDto(user.Id, user.CompanyId, user.Company.Name, user.Company.Slug, user.Username, user.DisplayName, user.Role);
        var token = CreateToken(userDto);

        return ServiceResult<LoginResponse>.Success(new LoginResponse(token, userDto));
    }

    public async Task<ServiceResult<LoginResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var companyName = request.CompanyName.Trim();
        var company = new Company
        {
            Name = companyName,
            Slug = await CreateUniqueCompanySlugAsync(companyName, cancellationToken)
        };

        var user = new AppUser
        {
            Company = company,
            Username = username,
            DisplayName = request.DisplayName.Trim(),
            Role = UserRoles.Admin,
            PasswordHash = HashPassword(request.Password)
        };

        dbContext.Companies.Add(company);
        dbContext.AppUsers.Add(user);
        dbContext.AppSettings.Add(new AppSettings { Company = company, CompanyName = companyName });
        await dbContext.SaveChangesAsync(cancellationToken);

        var userDto = new UserDto(user.Id, user.CompanyId, company.Name, company.Slug, user.Username, user.DisplayName, user.Role);
        var token = CreateToken(userDto);

        return ServiceResult<LoginResponse>.Success(new LoginResponse(token, userDto));
    }

    public async Task<UserDto?> GetCurrentUserAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var header = request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? header["Bearer ".Length..]
            : string.Empty;

        var payload = ReadToken(token);
        if (payload is null)
        {
            return null;
        }

        var user = await dbContext.AppUsers
            .AsNoTracking()
            .Include(item => item.Company)
            .SingleOrDefaultAsync(item => item.Id == payload.UserId && item.CompanyId == payload.CompanyId, cancellationToken);

        return user is null
            ? null
            : new UserDto(user.Id, user.CompanyId, user.Company.Name, user.Company.Slug, user.Username, user.DisplayName, user.Role);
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

    private static bool VerifyPassword(string password, string storedHash)
    {
        if (!storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
        {
            var legacyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(legacyHash),
                Encoding.UTF8.GetBytes(storedHash));
        }

        var parts = storedHash.Split('$');
        if (parts.Length != 4 || !int.TryParse(parts[1], out var iterations))
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[2]);
        var expectedKey = Convert.FromBase64String(parts[3]);
        var actualKey = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedKey.Length);
        return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
    }

    private string CreateToken(UserDto user)
    {
        var payload = new AuthTokenPayload(user.Id, user.CompanyId, DateTimeOffset.UtcNow.AddHours(12).ToUnixTimeSeconds());
        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
        var encodedPayload = Base64UrlEncode(payloadBytes);
        var signature = Sign(encodedPayload);
        return $"{encodedPayload}.{signature}";
    }

    private AuthTokenPayload? ReadToken(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 2)
        {
            return null;
        }

        var expectedSignature = Sign(parts[0]);
        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedSignature),
            Encoding.UTF8.GetBytes(parts[1])))
        {
            return null;
        }

        try
        {
            var payload = JsonSerializer.Deserialize<AuthTokenPayload>(Base64UrlDecode(parts[0]), JsonOptions);
            if (payload is null || payload.ExpiresAtUtc <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            {
                return null;
            }

            return payload;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private string Sign(string value)
    {
        var key = Encoding.UTF8.GetBytes(configuration["Auth:TokenSigningKey"] ?? "development-only-token-signing-key-change-this");
        var signature = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(value));
        return Base64UrlEncode(signature);
    }

    private static string Base64UrlEncode(byte[] value)
    {
        return Convert.ToBase64String(value)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value
            .Replace('-', '+')
            .Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        return Convert.FromBase64String(padded);
    }

    private async Task<string> CreateUniqueCompanySlugAsync(string companyName, CancellationToken cancellationToken)
    {
        var baseSlug = NormalizeSlug(companyName);

        if (string.IsNullOrWhiteSpace(baseSlug))
        {
            baseSlug = "company";
        }

        var slug = baseSlug;
        var suffix = 2;
        while (await dbContext.Companies.AnyAsync(company => company.Slug == slug, cancellationToken))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        return slug;
    }

    private static string NormalizeSlug(string value)
    {
        return new string(value
            .Trim()
            .ToLowerInvariant()
            .Select(character => char.IsLetterOrDigit(character) ? character : '-')
            .ToArray())
            .Trim('-');
    }

    private sealed record AuthTokenPayload(int UserId, int CompanyId, long ExpiresAtUtc);
}
