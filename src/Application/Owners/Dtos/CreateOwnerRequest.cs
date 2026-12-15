using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Owners.Dtos;

/// <summary>
/// Request payload for <c>POST /owners</c>.
/// </summary>
public sealed class CreateOwnerRequest
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; init; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Phone { get; init; } = string.Empty;

    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [MaxLength(500)]
    public string Address { get; init; } = string.Empty;
}
