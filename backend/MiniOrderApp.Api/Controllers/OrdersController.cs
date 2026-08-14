using Microsoft.AspNetCore.Mvc;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;
using MiniOrderApp.Api.Services;
using System.Text;

namespace MiniOrderApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(IOrderService orderService, IAuthService authService, IAdminService adminService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDetailDto>> CreateOrder(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin, UserRoles.Sales], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await orderService.CreateOrderAsync(auth.Value!.CompanyId, request, auth.Value.DisplayName, cancellationToken);
        if (!result.Succeeded)
        {
            var status = result.ErrorType switch
            {
                ServiceErrorType.NotFound => StatusCodes.Status404NotFound,
                ServiceErrorType.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };

            return StatusCode(status, new ProblemDetails
            {
                Title = result.ErrorType?.ToString(),
                Detail = result.ErrorMessage,
                Status = status
            });
        }

        return CreatedAtAction(nameof(GetOrder), new { id = result.Value!.Id }, result.Value);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderSummaryDto>>> GetOrders(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var orders = await orderService.GetOrdersAsync(auth.Value!.CompanyId, status, cancellationToken);
        return Ok(orders);
    }

    [HttpGet("analytics")]
    [ProducesResponseType(typeof(OrderAnalyticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderAnalyticsDto>> GetAnalytics(CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var analytics = await orderService.GetAnalyticsAsync(auth.Value!.CompanyId, cancellationToken);
        return Ok(analytics);
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportOrdersCsv(
        [FromQuery] string? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var orders = await orderService.GetOrdersAsync(auth.Value!.CompanyId, status, cancellationToken);
        if (from.HasValue)
        {
            orders = orders
                .Where(order => order.CreatedAtUtc.Date >= from.Value.Date)
                .ToList();
        }

        if (to.HasValue)
        {
            orders = orders
                .Where(order => order.CreatedAtUtc.Date <= to.Value.Date)
                .ToList();
        }

        var builder = new StringBuilder();
        builder.AppendLine("Siparis No;Musteri;Tarih;Durum;Toplam Tutar;Toplam Adet");
        foreach (var order in orders)
        {
            builder
                .Append(EscapeCsv(order.Id.ToString())).Append(';')
                .Append(EscapeCsv(order.CustomerName)).Append(';')
                .Append(EscapeCsv(order.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm"))).Append(';')
                .Append(EscapeCsv(order.Status)).Append(';')
                .Append(EscapeCsv(order.TotalAmount.ToString("0.00"))).Append(';')
                .Append(EscapeCsv(order.TotalQuantity.ToString()))
                .AppendLine();
        }

        var bom = Encoding.UTF8.GetPreamble();
        var content = Encoding.UTF8.GetBytes(builder.ToString());
        return File(bom.Concat(content).ToArray(), "text/csv; charset=utf-8", $"siparis-raporu-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailDto>> GetOrder(int id, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var order = await orderService.GetOrderByIdAsync(auth.Value!.CompanyId, id, cancellationToken);
        if (order is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Order not found",
                Detail = $"Order with id {id} was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(order);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDetailDto>> UpdateStatus(
        int id,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin, UserRoles.Warehouse], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await orderService.UpdateOrderStatusAsync(auth.Value!.CompanyId, id, request, auth.Value.DisplayName, cancellationToken);
        return ToOrderActionResult(result);
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailDto>> CancelOrder(int id, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin, UserRoles.Sales], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await orderService.CancelOrderAsync(auth.Value!.CompanyId, id, auth.Value.DisplayName, cancellationToken);
        return ToOrderActionResult(result);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteOrder(int id, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, [UserRoles.Admin], cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var result = await orderService.DeleteOrderAsync(auth.Value!.CompanyId, id, auth.Value.DisplayName, cancellationToken);
        if (result.Succeeded)
        {
            return NoContent();
        }

        return NotFound(new ProblemDetails
        {
            Title = "Order not found",
            Detail = result.ErrorMessage,
            Status = StatusCodes.Status404NotFound
        });
    }

    [HttpGet("{id:int}/invoice")]
    public async Task<IActionResult> DownloadInvoice(int id, CancellationToken cancellationToken)
    {
        var auth = await authService.RequireRoleAsync(Request, UserRoles.All, cancellationToken);
        if (!auth.Succeeded) return auth.ErrorType == ServiceErrorType.Unauthorized ? Unauthorized() : StatusCode(StatusCodes.Status403Forbidden);

        var order = await orderService.GetOrderByIdAsync(auth.Value!.CompanyId, id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        var settings = await adminService.GetSettingsAsync(auth.Value.CompanyId, cancellationToken);
        var taxRate = settings.TaxRate / 100m;
        var subtotal = taxRate > 0 ? Math.Round(order.TotalAmount / (1 + taxRate), 2) : order.TotalAmount;
        var tax = order.TotalAmount - subtotal;

        var lines = new List<string>
        {
            "DEPOSYSTEM FATURA",
            $"Firma: {settings.CompanyName}",
            $"Siparis No: {order.Id}",
            $"Musteri: {order.CustomerName}",
            $"Tarih: {order.CreatedAtUtc:yyyy-MM-dd HH:mm}",
            $"Durum: {order.Status}",
            $"Para Birimi: {settings.CurrencyCode}",
            "--------------------------------"
        };

        lines.AddRange(order.Items.Select(item => $"{item.ProductStockCode} | {item.ProductName} | {item.Quantity} x {Money(item.UnitPrice, settings.CurrencyCode)} = {Money(item.LineTotal, settings.CurrencyCode)}"));
        lines.Add("--------------------------------");
        lines.Add($"Ara Toplam: {Money(subtotal, settings.CurrencyCode)}");
        lines.Add($"KDV (%{settings.TaxRate:0.##}): {Money(tax, settings.CurrencyCode)}");
        lines.Add($"Genel Toplam: {Money(order.TotalAmount, settings.CurrencyCode)}");

        var bytes = SimplePdf.Create(string.Join("\n", lines));
        return File(bytes, "application/pdf", $"siparis-{order.Id}-fatura.pdf");
    }

    private static string Money(decimal amount, string currencyCode)
    {
        return $"{amount:0.00} {currencyCode}";
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains('"') || value.Contains(';') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }

    private ActionResult<OrderDetailDto> ToOrderActionResult(ServiceResult<OrderDetailDto> result)
    {
        if (result.Succeeded)
        {
            return Ok(result.Value);
        }

        var status = result.ErrorType switch
        {
            ServiceErrorType.NotFound => StatusCodes.Status404NotFound,
            ServiceErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return StatusCode(status, new ProblemDetails
        {
            Title = result.ErrorType?.ToString(),
            Detail = result.ErrorMessage,
            Status = status
        });
    }
}

internal static class SimplePdf
{
    public static byte[] Create(string text)
    {
        var safeText = text
            .Replace("\\", "\\\\")
            .Replace("(", "\\(")
            .Replace(")", "\\)")
            .Replace("\r", string.Empty)
            .Replace("\n", ") Tj T* (");

        var stream = $"BT /F1 12 Tf 48 780 Td ({safeText}) Tj ET";
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}\nendstream"
        };

        var builder = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int> { 0 };
        foreach (var item in objects.Select((value, index) => new { value, index }))
        {
            offsets.Add(Encoding.ASCII.GetByteCount(builder.ToString()));
            builder.Append(item.index + 1).Append(" 0 obj\n").Append(item.value).Append("\nendobj\n");
        }

        var xrefOffset = Encoding.ASCII.GetByteCount(builder.ToString());
        builder.Append("xref\n0 6\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
        {
            builder.Append(offset.ToString("D10")).Append(" 00000 n \n");
        }

        builder.Append("trailer << /Size 6 /Root 1 0 R >>\nstartxref\n").Append(xrefOffset).Append("\n%%EOF");
        return Encoding.ASCII.GetBytes(builder.ToString());
    }
}
