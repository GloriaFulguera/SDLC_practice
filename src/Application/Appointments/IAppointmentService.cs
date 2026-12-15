using VeterinaryClinic.Application.Appointments.Dtos;

namespace VeterinaryClinic.Application.Appointments;

/// <summary>
/// Application service for Appointment read and creation operations.
/// State transitions are handled separately by the state machine (Increment 13).
/// </summary>
public interface IAppointmentService
{
    /// <summary>
    /// Creates a new appointment in the <c>Scheduled</c> status for the given pet and
    /// veterinarian.
    /// </summary>
    /// <param name="request">Appointment details.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created appointment.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the specified pet does not exist or has been soft-deleted.
    /// The caller should map this to HTTP 422 (Unprocessable Entity).
    /// </exception>
    Task<AppointmentResponse> CreateAsync(CreateAppointmentRequest request, CancellationToken ct = default);

    /// <summary>
    /// Returns a single appointment by Id with all line items loaded.
    /// </summary>
    /// <param name="id">Appointment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The appointment response including line items.</returns>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no appointment exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task<AppointmentResponse> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns all appointments with their line items.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<AppointmentResponse>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns all appointments for a specific pet, ordered by scheduled date descending.
    /// </summary>
    /// <param name="petId">Pet identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<AppointmentResponse>> GetByPetIdAsync(Guid petId, CancellationToken ct = default);
}
