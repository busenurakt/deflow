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
        return Ok(await adminService.GetAuditLogsAsync(cancellationToken));
    }

    [HttpGet("settings")]
    public async Task<ActionResult<AppSettingsDto>> GetSettings(CancellationToken cancellationToken)
    {
        return Ok(await adminService.GetSettingsAsync(cancellationToken));
    }

    [HttpPut("settings")]
    public async Task<ActionResult<AppSettingsDto>> UpdateSettings(AppSettingsDto request, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);
        return Ok(await adminService.UpdateSettingsAsync(request, auth.Value!.DisplayName, cancellationToken));
    }

    [HttpGet("backup")]
    public async Task<IActionResult> Backup(CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var backup = await adminService.CreateBackupAsync(cancellationToken);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(backup, new JsonSerializerOptions { WriteIndented = true });
        return File(bytes, "application/json", $"deposystem-backup-{DateTime.UtcNow:yyyyMMddHHmmss}.json");
    }
}
