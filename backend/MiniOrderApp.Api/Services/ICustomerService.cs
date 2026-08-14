using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(int companyId, string? search, CancellationToken cancellationToken);
    Task<ServiceResult<CustomerDto>> CreateCustomerAsync(int companyId, UpsertCustomerRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<CustomerDto>> UpdateCustomerAsync(int companyId, int id, UpsertCustomerRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteCustomerAsync(int companyId, int id, string actor, CancellationToken cancellationToken);
}
