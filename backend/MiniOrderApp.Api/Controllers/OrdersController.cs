using Microsoft.AspNetCore.Mvc;
using MiniOrderApp.Api.Dtos;
using MiniOrderApp.Api.Models;
using MiniOrderApp.Api.Services;
using System.Globalization;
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

        var orders = await orderService.GetOrdersAsync(auth.Value!.CompanyId, status, null, null, cancellationToken);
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

        var orders = await orderService.GetOrdersAsync(auth.Value!.CompanyId, status, from, to, cancellationToken);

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

        var bytes = SimplePdf.CreateInvoice(order, settings, subtotal, tax);
        return File(bytes, "application/pdf", $"siparis-{order.Id}-fatura.pdf");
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
    public static byte[] CreateInvoice(OrderDetailDto order, AppSettingsDto settings, decimal subtotal, decimal tax)
    {
        var content = new StringBuilder();

        content.AppendLine("0.07 0.44 0.38 RG");
        content.AppendLine("0.07 0.44 0.38 rg");
        content.AppendLine("48 754 499 2 re f");
        content.AppendLine("48 652 499 1 re f");
        content.AppendLine("48 348 499 1 re f");
        content.AppendLine("0.90 0.96 0.93 rg");
        content.AppendLine("48 684 236 52 re f");
        content.AppendLine("312 684 235 52 re f");
        content.AppendLine("48 600 499 28 re f");
        content.AppendLine("0.84 0.90 0.87 RG");
        content.AppendLine("48 684 236 52 re S");
        content.AppendLine("312 684 235 52 re S");
        content.AppendLine("48 582 499 46 re S");
        content.AppendLine("48 404 499 224 re S");
        content.AppendLine("48 188 300 94 re S");
        content.AppendLine("365 188 182 94 re S");

        content.AppendLine("0.76 0.91 0.84 rg");
        content.AppendLine("48 778 34 34 re f");
        AddText(content, 92, 792, 24, "deflow", bold: true, green: true);
        AddText(content, 92, 773, 10, "Stok - Siparis - Fatura", green: true);
        AddText(content, 402, 792, 22, "FATURA", bold: true);
        AddText(content, 402, 771, 10, $"Siparis No: #{order.Id}");

        AddText(content, 64, 720, 10, "Firma", bold: true, green: true);
        AddText(content, 64, 700, 13, settings.CompanyName, bold: true, maxLength: 26);
        AddText(content, 328, 720, 10, "Musteri", bold: true, green: true);
        AddText(content, 328, 700, 13, order.CustomerName, bold: true, maxLength: 26);

        AddText(content, 64, 640, 9, "Tarih");
        AddText(content, 64, 622, 11, $"{order.CreatedAtUtc:yyyy-MM-dd HH:mm}");
        AddText(content, 244, 640, 9, "Durum");
        AddText(content, 244, 622, 11, order.Status);
        AddText(content, 410, 640, 9, "Para Birimi");
        AddText(content, 410, 622, 11, settings.CurrencyCode);

        AddText(content, 64, 610, 9, "Stok Kodu", bold: true);
        AddText(content, 146, 610, 9, "Urun", bold: true);
        AddText(content, 344, 610, 9, "Adet", bold: true);
        AddText(content, 400, 610, 9, "Birim", bold: true);
        AddText(content, 486, 610, 9, "Tutar", bold: true);

        var y = 570;
        foreach (var item in order.Items.Take(10))
        {
            AddText(content, 64, y, 10, item.ProductStockCode);
            AddText(content, 146, y, 10, item.ProductName, bold: true, maxLength: 32);
            AddText(content, 344, y, 10, item.Quantity.ToString(CultureInfo.InvariantCulture));
            AddText(content, 400, y, 10, Money(item.UnitPrice, settings.CurrencyCode));
            AddText(content, 486, y, 10, Money(item.LineTotal, settings.CurrencyCode), bold: true);
            content.AppendLine($"48 {y - 12} 499 0.5 re f");
            y -= 30;
        }

        if (order.Items.Count > 10)
        {
            AddText(content, 64, y, 10, $"{order.Items.Count - 10} ek kalem toplam tutara dahildir.");
        }

        AddText(content, 64, 256, 11, "Not", bold: true, green: true);
        AddText(content, 64, 238, 9, "Bu belge deflow tarafindan otomatik uretilmistir.", maxLength: 48);
        AddText(content, 64, 222, 9, "Resmi fatura alanlari firma ayarlarina gore duzenlenir.", maxLength: 48);

        AddText(content, 386, 256, 9, "Ara Toplam");
        AddText(content, 476, 256, 9, Money(subtotal, settings.CurrencyCode), bold: true);
        AddText(content, 386, 234, 9, $"KDV (%{settings.TaxRate:0.##})");
        AddText(content, 476, 234, 9, Money(tax, settings.CurrencyCode), bold: true);
        content.AppendLine("0.90 0.96 0.93 rg");
        content.AppendLine("382 199 148 24 re f");
        AddText(content, 386, 207, 11, "Genel Toplam", bold: true, green: true);
        AddText(content, 476, 207, 11, Money(order.TotalAmount, settings.CurrencyCode), bold: true, green: true);

        AddText(content, 48, 138, 8, "deflow demo invoice - generated by MiniOrderApp.Api");

        var stream = content.ToString();
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>",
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
        builder.Append("xref\n0 7\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
        {
            builder.Append(offset.ToString("D10")).Append(" 00000 n \n");
        }

        builder.Append("trailer << /Size 7 /Root 1 0 R >>\nstartxref\n").Append(xrefOffset).Append("\n%%EOF");
        return Encoding.ASCII.GetBytes(builder.ToString());
    }

    private static void AddText(StringBuilder content, decimal x, decimal y, int size, string text, bool bold = false, bool green = false, int maxLength = 80)
    {
        var value = NormalizeText(text);
        if (value.Length > maxLength)
        {
            value = value[..Math.Max(0, maxLength - 3)] + "...";
        }

        content.AppendLine(green ? "0.07 0.44 0.38 rg" : "0.09 0.13 0.12 rg");
        content
            .Append("BT ")
            .Append(bold ? "/F2 " : "/F1 ")
            .Append(size.ToString(CultureInfo.InvariantCulture))
            .Append(" Tf ")
            .Append(x.ToString(CultureInfo.InvariantCulture))
            .Append(' ')
            .Append(y.ToString(CultureInfo.InvariantCulture))
            .Append(" Td (")
            .Append(EscapePdf(value))
            .AppendLine(") Tj ET");
    }

    private static string EscapePdf(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("(", "\\(")
            .Replace(")", "\\)")
            .Replace("\r", string.Empty)
            .Replace("\n", " ");
    }

    private static string NormalizeText(string value)
    {
        var normalized = value
            .Replace('ı', 'i')
            .Replace('İ', 'I')
            .Replace('ğ', 'g')
            .Replace('Ğ', 'G')
            .Replace('ü', 'u')
            .Replace('Ü', 'U')
            .Replace('ş', 's')
            .Replace('Ş', 'S')
            .Replace('ö', 'o')
            .Replace('Ö', 'O')
            .Replace('ç', 'c')
            .Replace('Ç', 'C');

        return new string(normalized.Select(character => character <= 127 ? character : '?').ToArray());
    }

    private static string Money(decimal amount, string currencyCode)
    {
        return $"{amount:0.00} {currencyCode}";
    }
}
