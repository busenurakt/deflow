using MiniOrderApp.Api.Dtos;

namespace MiniOrderApp.Api.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(string? search, CancellationToken cancellationToken);
    Task<ServiceResult<CustomerDto>> CreateCustomerAsync(UpsertCustomerRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<CustomerDto>> UpdateCustomerAsync(int id, UpsertCustomerRequest request, string actor, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteCustomerAsync(int id, string actor, CancellationToken cancellationToken);
}
