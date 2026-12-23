using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.MedicalRecords.Dtos;

/// <summary>
/// Request body for creating a medical record for an appointment.
/// </summary>
public sealed class CreateMedicalRecordRequest
{
    /// <summary>Identifier of the veterinarian recording this entry.</summary>
    [Required]
    public Guid? VeterinarianId { get; init; }

    /// <summary>Patient history and reason for the visit. Must not be empty.</summary>
    [Required]
    [MaxLength(4000)]
    public string Anamnesis { get; init; } = string.Empty;

    /// <summary>Clinical diagnosis. Must not be empty.</summary>
    [Required]
    [MaxLength(2000)]
    public string Diagnosis { get; init; } = string.Empty;

    /// <summary>Prescribed treatment plan. Must not be empty.</summary>
    [Required]
    [MaxLength(4000)]
    public string TreatmentPlan { get; init; } = string.Empty;
}
