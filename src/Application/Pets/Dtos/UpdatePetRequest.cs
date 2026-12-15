using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Pets.Dtos;

/// <summary>
/// Request payload for <c>PUT /pets/{id}</c>.
/// All fields are optional; only provided non-null values are applied.
/// </summary>
public sealed class UpdatePetRequest
{
    [MaxLength(100)]
    public string? Name { get; init; }

    [MaxLength(100)]
    public string? Species { get; init; }

    [MaxLength(100)]
    public string? Breed { get; init; }

    public DateOnly? DateOfBirth { get; init; }

    [MaxLength(50)]
    public string? MicrochipNumber { get; init; }

    [MaxLength(50)]
    public string? TattooNumber { get; init; }
}
