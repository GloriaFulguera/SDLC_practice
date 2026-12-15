using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Owners.Dtos;

/// <summary>
/// Request payload for <c>PUT /owners/{id}</c>.
/// All fields are optional; only provided non-null values are applied.
/// </summary>
public sealed class UpdateOwnerRequest
{
    [MaxLength(100)]
    public string? FirstName { get; init; }

    [MaxLength(100)]
    public string? LastName { get; init; }

    [MaxLength(20)]
    public string? Phone { get; init; }

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; init; }

    [MaxLength(500)]
    public string? Address { get; init; }
}
