namespace VeterinaryClinic.Application.MedicalRecords.Dtos;

/// <summary>
/// Read model returned from medical record endpoints.
/// </summary>
public sealed class MedicalRecordResponse
{
    public Guid Id { get; init; }
    public Guid AppointmentId { get; init; }
    public Guid VeterinarianId { get; init; }
    public string Anamnesis { get; init; } = string.Empty;
    public string Diagnosis { get; init; } = string.Empty;
    public string TreatmentPlan { get; init; } = string.Empty;
    public DateTimeOffset RecordedAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
