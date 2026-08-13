using System.ComponentModel.DataAnnotations;

namespace MiniOrderApp.Api.Dtos;

public record CustomerDto(
    int Id,
    string Name,
    string Phone,
    string Email,
    string Address,
    string TaxNumber);

public class UpsertCustomerRequest
{
    [Required]
    [MinLength(2)]
    [MaxLength(160)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(80)]
    public string Phone { get; init; } = string.Empty;

    [MaxLength(160)]
    public string Email { get; init; } = string.Empty;

    [MaxLength(240)]
    public string Address { get; init; } = string.Empty;

    [MaxLength(80)]
    public string TaxNumber { get; init; } = string.Empty;
}
