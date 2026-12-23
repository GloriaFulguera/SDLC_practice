namespace VeterinaryClinic.Application.Prescriptions.Dtos;

/// <summary>
/// Read model for a single medication item within a prescription response.
/// </summary>
public sealed class PrescriptionItemResponse
{
    public Guid Id { get; init; }
    public string MedicationName { get; init; } = string.Empty;
    public string Dosage { get; init; } = string.Empty;
    public string Frequency { get; init; } = string.Empty;
    public int DurationDays { get; init; }
}
