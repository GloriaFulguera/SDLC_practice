using VeterinaryClinic.Application.Prescriptions.Dtos;

namespace VeterinaryClinic.Application.Prescriptions;

/// <summary>
/// Application service for creating and reading prescriptions.
/// </summary>
public interface IPrescriptionService
{
    /// <summary>
    /// Issues a new prescription for the specified appointment.
    /// The <c>PetId</c> is derived from the appointment automatically.
    /// </summary>
    /// <exception cref="KeyNotFoundException">Appointment not found. Maps to HTTP 404.</exception>
    /// <exception cref="InvalidOperationException">
    /// Appointment is in <c>Closed</c> status. Maps to HTTP 422.
    /// </exception>
    Task<PrescriptionResponse> CreateAsync(
        Guid appointmentId,
        CreatePrescriptionRequest request,
        CancellationToken ct = default);

    /// <summary>
    /// Returns all prescriptions for the given appointment, ordered by issued date descending.
    /// </summary>
    Task<IReadOnlyList<PrescriptionResponse>> GetByAppointmentIdAsync(
        Guid appointmentId,
        CancellationToken ct = default);
}
