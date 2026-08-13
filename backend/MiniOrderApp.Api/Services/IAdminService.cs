using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IAdminService
{
    Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(CancellationToken cancellationToken);
    Task<AppSettingsDto> GetSettingsAsync(CancellationToken cancellationToken);
    Task<AppSettingsDto> UpdateSettingsAsync(AppSettingsDto request, string actor, CancellationToken cancellationToken);
    Task<BackupDto> CreateBackupAsync(CancellationToken cancellationToken);
}
