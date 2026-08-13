using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;

namespace MiniOrderApp.Api.Services;

public class CustomerService(AppDbContext dbContext, IAuditService auditService) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(string? search, CancellationToken cancellationToken)
    {
        var query = dbContext.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(customer =>
                customer.Name.ToLower().Contains(term) ||
                customer.Email.ToLower().Contains(term) ||
                customer.Phone.ToLower().Contains(term));
        }

        return await query
            .OrderBy(customer => customer.Name)
            .Select(customer => new CustomerDto(
                customer.Id,
                customer.Name,
                customer.Phone,
                customer.Email,
                customer.Address,
                customer.TaxNumber))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<CustomerDto>> CreateCustomerAsync(UpsertCustomerRequest request, string actor, CancellationToken cancellationToken)
    {
        var customer = new Customer
        {
            Name = request.Name.Trim(),
            Phone = request.Phone.Trim(),
            Email = request.Email.Trim(),
            Address = request.Address.Trim(),
            TaxNumber = request.TaxNumber.Trim()
        };

        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("CustomerCreated", "Customer", customer.Id.ToString(), actor, customer.Name, cancellationToken);
        return ServiceResult<CustomerDto>.Success(MapCustomer(customer));
    }

    public async Task<ServiceResult<CustomerDto>> UpdateCustomerAsync(int id, UpsertCustomerRequest request, string actor, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers.SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);
        if (customer is null)
        {
            return ServiceResult<CustomerDto>.Failure("Customer not found.", ServiceErrorType.NotFound);
        }

        customer.Name = request.Name.Trim();
        customer.Phone = request.Phone.Trim();
        customer.Email = request.Email.Trim();
        customer.Address = request.Address.Trim();
        customer.TaxNumber = request.TaxNumber.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("CustomerUpdated", "Customer", customer.Id.ToString(), actor, customer.Name, cancellationToken);
        return ServiceResult<CustomerDto>.Success(MapCustomer(customer));
    }

    public async Task<ServiceResult<bool>> DeleteCustomerAsync(int id, string actor, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers.SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);
        if (customer is null)
        {
            return ServiceResult<bool>.Failure("Customer not found.", ServiceErrorType.NotFound);
        }

        var hasOrders = await dbContext.Orders.AnyAsync(order => order.CustomerId == id, cancellationToken);
        if (hasOrders)
        {
            return ServiceResult<bool>.Failure("Customer has order history and cannot be deleted.", ServiceErrorType.Conflict);
        }

        dbContext.Customers.Remove(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("CustomerDeleted", "Customer", id.ToString(), actor, customer.Name, cancellationToken);
        return ServiceResult<bool>.Success(true);
    }

    private static CustomerDto MapCustomer(Customer customer)
    {
        return new CustomerDto(customer.Id, customer.Name, customer.Phone, customer.Email, customer.Address, customer.TaxNumber);
    }
}
