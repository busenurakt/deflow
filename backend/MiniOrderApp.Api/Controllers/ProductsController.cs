using Microsoft.AspNetCore.Mvc;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;
using MiniOrderApp.Api.Services;

namespace MiniOrderApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(IProductService productService, IAuthService authService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetProducts(
        [FromQuery] string? search,
        [FromQuery] string? category,
        CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var products = await productService.GetProductsAsync(auth.Value!.CompanyId, search, category, cancellationToken);
        return Ok(products);
    }

    [HttpGet("categories")]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetCategories(CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var categories = await productService.GetCategoriesAsync(auth.Value!.CompanyId, cancellationToken);
        return Ok(categories);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetProduct(int id, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var product = await productService.GetProductByIdAsync(auth.Value!.CompanyId, id, cancellationToken);
        if (product is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Product not found",
                Detail = $"Product with id {id} was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(product);
    }

    [HttpPatch("{id:int}/stock")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> UpdateStock(
        int id,
        UpdateProductStockRequest request,
        CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin, UserRoles.Warehouse], cancellationToken);
        if (!auth.Succeeded)
        {
            return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);
        }

        var result = await productService.UpdateProductStockAsync(auth.Value!.CompanyId, id, request, auth.Value.DisplayName, cancellationToken);
        if (!result.Succeeded)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Product not found",
                Detail = result.ErrorMessage,
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(result.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProductDto>> CreateProduct(UpsertProductRequest request, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await productService.CreateProductAsync(auth.Value!.CompanyId, request, auth.Value.DisplayName, cancellationToken);
        if (!result.Succeeded) return StatusCode(result.ErrorType == ServiceErrorType.Conflict ? 409 : 400, new ProblemDetails { Detail = result.ErrorMessage });
        return CreatedAtAction(nameof(GetProduct), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductDto>> UpdateProduct(int id, UpsertProductRequest request, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await productService.UpdateProductAsync(auth.Value!.CompanyId, id, request, auth.Value.DisplayName, cancellationToken);
        if (!result.Succeeded) return StatusCode(result.ErrorType == ServiceErrorType.Conflict ? 409 : 404, new ProblemDetails { Detail = result.ErrorMessage });
        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await productService.DeleteProductAsync(auth.Value!.CompanyId, id, auth.Value.DisplayName, cancellationToken);
        if (result.Succeeded) return NoContent();
        return StatusCode(result.ErrorType == ServiceErrorType.Conflict ? 409 : 404, new ProblemDetails { Detail = result.ErrorMessage });
    }
}
