using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Prescriptions.Dtos;

/// <summary>
/// Represents a single medication entry within a prescription being created.
/// </summary>
public sealed class CreatePrescriptionItemRequest
{
    /// <summary>Name of the medication. Must not be empty.</summary>
    [Required]
    [MaxLength(200)]
    public string MedicationName { get; init; } = string.Empty;

    /// <summary>Dosage per administration, e.g. "10 mg". Must not be empty.</summary>
    [Required]
    [MaxLength(100)]
    public string Dosage { get; init; } = string.Empty;

    /// <summary>Administration frequency, e.g. "twice daily". Must not be empty.</summary>
    [Required]
    [MaxLength(100)]
    public string Frequency { get; init; } = string.Empty;

    /// <summary>Duration of the medication course in days. Must be greater than zero.</summary>
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "DurationDays must be greater than zero.")]
    public int DurationDays { get; init; }
}
