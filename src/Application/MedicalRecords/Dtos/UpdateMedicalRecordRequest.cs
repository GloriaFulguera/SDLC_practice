using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.MedicalRecords.Dtos;

/// <summary>
/// Request body for updating an existing medical record.
/// All fields are optional — only non-null, non-whitespace values are applied.
/// </summary>
public sealed class UpdateMedicalRecordRequest
{
    /// <summary>Patient history and reason for the visit. Leave <c>null</c> to retain the existing value.</summary>
    [MaxLength(4000)]
    public string? Anamnesis { get; init; }

    /// <summary>Clinical diagnosis. Leave <c>null</c> to retain the existing value.</summary>
    [MaxLength(2000)]
    public string? Diagnosis { get; init; }

    /// <summary>Prescribed treatment plan. Leave <c>null</c> to retain the existing value.</summary>
    [MaxLength(4000)]
    public string? TreatmentPlan { get; init; }
}
