using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Inventory.Dtos;

/// <summary>
/// Request payload for <c>POST /medications</c>.
/// </summary>
public sealed class CreateMedicationRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Unit { get; init; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "CurrentStock must be non-negative.")]
    public int CurrentStock { get; init; }

    [Range(0, (double)decimal.MaxValue, ErrorMessage = "UnitPrice must be non-negative.")]
    public decimal UnitPrice { get; init; }
}
