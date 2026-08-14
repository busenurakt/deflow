using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface IAdminService
{
    Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(int companyId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(int companyId, CancellationToken cancellationToken);
    Task<ServiceResult<AdminUserDto>> CreateUserAsync(int companyId, CreateUserRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<AdminUserDto>> UpdateUserAsync(int companyId, int id, UpdateUserRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteUserAsync(int companyId, int id, int currentUserId, string actor, CancellationToken cancellationToken);
    Task<AppSettingsDto> GetSettingsAsync(int companyId, CancellationToken cancellationToken);
    Task<AppSettingsDto> UpdateSettingsAsync(int companyId, AppSettingsDto request, string actor, CancellationToken cancellationToken);
    Task<BackupDto> CreateBackupAsync(int companyId, CancellationToken cancellationToken);
}
