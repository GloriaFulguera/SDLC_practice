using VeterinaryClinic.Application.Appointments.Dtos;

namespace VeterinaryClinic.Application.Appointments;

/// <summary>
/// Application service for Appointment CRUD, state transitions, and line-item management.
/// State transitions are centralized via the <c>AppointmentStateMachine</c> domain service.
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

    /// <summary>
    /// Transitions the appointment to a new status using the centralised state machine.
    /// </summary>
    /// <param name="id">Appointment identifier.</param>
    /// <param name="request">Transition request containing target status and optional reason/balance.</param>
    /// <param name="userId">UserId of the user performing the transition (written to audit log).</param>
    /// <param name="isAdmin"><see langword="true"/> when the acting user holds the Admin role.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Thrown when the appointment does not exist. Maps to HTTP 404.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the state machine rejects the transition. Maps to HTTP 422.
    /// </exception>
    Task<AppointmentResponse> TransitionAsync(
        Guid id,
        TransitionRequest request,
        Guid userId,
        bool isAdmin,
        CancellationToken ct = default);

    /// <summary>
    /// Rolls back the appointment one step on the main chain. Admin only.
    /// </summary>
    /// <param name="id">Appointment identifier.</param>
    /// <param name="userId">UserId of the Admin performing the rollback (written to audit log).</param>
    /// <param name="isAdmin"><see langword="true"/> when the acting user holds the Admin role.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Thrown when the appointment does not exist. Maps to HTTP 404.</exception>
    /// <exception cref="UnauthorizedAccessException">
    /// Thrown when <paramref name="isAdmin"/> is <see langword="false"/>. Maps to HTTP 403.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the rollback is not permitted from the current status. Maps to HTTP 422.
    /// </exception>
    Task<AppointmentResponse> RollbackAsync(
        Guid id,
        Guid userId,
        bool isAdmin,
        CancellationToken ct = default);

    /// <summary>
    /// Adds a new line item to the appointment and updates the computed total amount.
    /// </summary>
    /// <param name="appointmentId">Appointment identifier.</param>
    /// <param name="request">Line item details.</param>
    /// <param name="userId">UserId of the user adding the line item (written to audit log).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Thrown when the appointment does not exist. Maps to HTTP 404.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the appointment is in a terminal state (Closed or Cancelled). Maps to HTTP 422.
    /// </exception>
    Task<AppointmentResponse> AddLineItemAsync(
        Guid appointmentId,
        AddLineItemRequest request,
        Guid userId,
        CancellationToken ct = default);

    /// <summary>
    /// Removes a line item from the appointment and updates the computed total amount.
    /// </summary>
    /// <param name="appointmentId">Appointment identifier.</param>
    /// <param name="lineItemId">Line item identifier.</param>
    /// <param name="userId">UserId of the user removing the line item (written to audit log).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when the appointment or line item does not exist. Maps to HTTP 404.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the appointment is in a terminal state (Closed or Cancelled). Maps to HTTP 422.
    /// </exception>
    Task DeleteLineItemAsync(
        Guid appointmentId,
        Guid lineItemId,
        Guid userId,
        CancellationToken ct = default);
}
