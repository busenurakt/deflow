using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;
using MiniOrderApp.Api.Services;

namespace MiniOrderApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController(IAdminService adminService, IAuthService authService) : ControllerBase
{
    [HttpGet("audit")]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> GetAudit(CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);
        return Ok(await adminService.GetAuditLogsAsync(auth.Value!.CompanyId, cancellationToken));
    }

    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<AdminUserDto>>> GetUsers(CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);
        return Ok(await adminService.GetUsersAsync(auth.Value!.CompanyId, cancellationToken));
    }

    [HttpPost("users")]
    public async Task<ActionResult<AdminUserDto>> CreateUser(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await adminService.CreateUserAsync(auth.Value!.CompanyId, request, auth.Value.DisplayName, cancellationToken);
        return ToUserResult(result, created: true);
    }

    [HttpPut("users/{id:int}")]
    public async Task<ActionResult<AdminUserDto>> UpdateUser(int id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await adminService.UpdateUserAsync(auth.Value!.CompanyId, id, request, auth.Value.DisplayName, cancellationToken);
        return ToUserResult(result);
    }

    [HttpDelete("users/{id:int}")]
    public async Task<IActionResult> DeleteUser(int id, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await adminService.DeleteUserAsync(auth.Value!.CompanyId, id, auth.Value.Id, auth.Value.DisplayName, cancellationToken);
        if (result.Succeeded) return NoContent();
        return StatusCode(ToStatusCode(result.ErrorType), new ProblemDetails { Detail = result.ErrorMessage, Status = ToStatusCode(result.ErrorType) });
    }

    [HttpGet("settings")]
    public async Task<ActionResult<AppSettingsDto>> GetSettings(CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);
        return Ok(await adminService.GetSettingsAsync(auth.Value!.CompanyId, cancellationToken));
    }

    [HttpPut("settings")]
    public async Task<ActionResult<AppSettingsDto>> UpdateSettings(AppSettingsDto request, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);
        return Ok(await adminService.UpdateSettingsAsync(auth.Value!.CompanyId, request, auth.Value.DisplayName, cancellationToken));
    }

    [HttpGet("backup")]
    public async Task<IActionResult> Backup(CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var backup = await adminService.CreateBackupAsync(auth.Value!.CompanyId, cancellationToken);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(backup, new JsonSerializerOptions { WriteIndented = true });
        return File(bytes, "application/json", $"deposystem-backup-{DateTime.UtcNow:yyyyMMddHHmmss}.json");
    }

    private ActionResult<AdminUserDto> ToUserResult(ServiceResult<AdminUserDto> result, bool created = false)
    {
        if (result.Succeeded)
        {
            return created ? CreatedAtAction(nameof(GetUsers), result.Value) : Ok(result.Value);
        }

        var status = ToStatusCode(result.ErrorType);
        return StatusCode(status, new ProblemDetails { Detail = result.ErrorMessage, Status = status });
    }

    private static int ToStatusCode(ServiceErrorType? errorType)
    {
        return errorType switch
        {
            ServiceErrorType.NotFound => StatusCodes.Status404NotFound,
            ServiceErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };
    }
}
