using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IAdminService
{
    Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(CancellationToken cancellationToken);
    Task<ServiceResult<AdminUserDto>> CreateUserAsync(CreateUserRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<AdminUserDto>> UpdateUserAsync(int id, UpdateUserRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteUserAsync(int id, int currentUserId, string actor, CancellationToken cancellationToken);
    Task<AppSettingsDto> GetSettingsAsync(CancellationToken cancellationToken);
    Task<AppSettingsDto> UpdateSettingsAsync(AppSettingsDto request, string actor, CancellationToken cancellationToken);
    Task<BackupDto> CreateBackupAsync(CancellationToken cancellationToken);
}
