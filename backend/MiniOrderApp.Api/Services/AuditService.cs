using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Services;

public class AuditService(AppDbContext dbContext) : IAuditService
{
    public async Task LogAsync(int companyId, string action, string entityName, string entityId, string actor, string detail, CancellationToken cancellationToken)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            CompanyId = companyId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Actor = actor,
            Detail = detail
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
