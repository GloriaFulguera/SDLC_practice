namespace VeterinaryClinic.Application.Prescriptions.Dtos;

/// <summary>
/// Read model returned from prescription endpoints.
/// </summary>
public sealed class PrescriptionResponse
{
    public Guid Id { get; init; }
    public Guid AppointmentId { get; init; }
    public Guid PetId { get; init; }
    public Guid VeterinarianId { get; init; }
    public string Notes { get; init; } = string.Empty;
    public DateTimeOffset IssuedAt { get; init; }
    public IReadOnlyList<PrescriptionItemResponse> Items { get; init; }
        = Array.Empty<PrescriptionItemResponse>();
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
