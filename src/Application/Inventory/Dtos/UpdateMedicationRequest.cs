using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Inventory.Dtos;

/// <summary>
/// Request payload for <c>PUT /medications/{id}</c>.
/// All fields are optional; only provided non-null values are applied.
/// </summary>
public sealed class UpdateMedicationRequest
{
    [MaxLength(200)]
    public string? Name { get; init; }

    [MaxLength(1000)]
    public string? Description { get; init; }

    [MaxLength(50)]
    public string? Unit { get; init; }

    [Range(0, int.MaxValue, ErrorMessage = "CurrentStock must be non-negative.")]
    public int? CurrentStock { get; init; }

    [Range(0, (double)decimal.MaxValue, ErrorMessage = "UnitPrice must be non-negative.")]
    public decimal? UnitPrice { get; init; }

    /// <summary>
    /// When set, explicitly activates or deactivates the medication.
    /// Inactive medications are excluded from default <c>GET /medications</c> responses.
    /// </summary>
    public bool? IsActive { get; init; }
}
