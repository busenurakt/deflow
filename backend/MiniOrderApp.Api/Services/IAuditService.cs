namespace MiniOrderApp.Api.Services;

public interface IAuditService
{
    Task LogAsync(int companyId, string action, string entityName, string entityId, string actor, string detail, CancellationToken cancellationToken);
}
