using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Pets.Dtos;

/// <summary>
/// Request payload for <c>POST /owners/{ownerId}/pets</c>.
/// </summary>
public sealed class CreatePetRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(100)]
    public string Species { get; init; } = string.Empty;

    [MaxLength(100)]
    public string Breed { get; init; } = string.Empty;

    [Required]
    public DateOnly DateOfBirth { get; init; }

    [MaxLength(50)]
    public string? MicrochipNumber { get; init; }

    [MaxLength(50)]
    public string? TattooNumber { get; init; }
}
