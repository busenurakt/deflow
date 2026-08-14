using Microsoft.AspNetCore.Mvc;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;
using MiniOrderApp.Api.Services;

namespace MiniOrderApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomersController(ICustomerService customerService, IAuthService authService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetCustomers([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        return Ok(await customerService.GetCustomersAsync(auth.Value!.CompanyId, search, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> CreateCustomer(UpsertCustomerRequest request, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin, UserRoles.Sales], cancellationToken);
        if (!auth.Succeeded) return ToAuthResult<CustomerDto>(auth);

        var result = await customerService.CreateCustomerAsync(auth.Value!.CompanyId, request, auth.Value.DisplayName, cancellationToken);
        return CreatedAtAction(nameof(GetCustomers), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerDto>> UpdateCustomer(int id, UpsertCustomerRequest request, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin, UserRoles.Sales], cancellationToken);
        if (!auth.Succeeded) return ToAuthResult<CustomerDto>(auth);

        var result = await customerService.UpdateCustomerAsync(auth.Value!.CompanyId, id, request, auth.Value.DisplayName, cancellationToken);
        return ToResult(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCustomer(int id, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await customerService.DeleteCustomerAsync(auth.Value!.CompanyId, id, auth.Value.DisplayName, cancellationToken);
        if (result.Succeeded) return NoContent();
        return StatusCode(result.ErrorType == ServiceErrorType.Conflict ? 409 : 404, new ProblemDetails { Detail = result.ErrorMessage });
    }

    private ActionResult<T> ToResult<T>(ServiceResult<T> result)
    {
        if (result.Succeeded) return Ok(result.Value);
        return StatusCode(result.ErrorType == ServiceErrorType.Conflict ? 409 : 404, new ProblemDetails { Detail = result.ErrorMessage });
    }

    private ActionResult<T> ToAuthResult<T>(ServiceResult<UserDto> result)
    {
        return result.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);
    }
}
