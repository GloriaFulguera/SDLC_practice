using VeterinaryClinic.Application.Common;
using VeterinaryClinic.Domain.Appointments;

namespace VeterinaryClinic.Application.Appointments;

/// <summary>
/// Repository for <see cref="Appointment"/> persistence and appointment-specific queries.
/// </summary>
public interface IAppointmentRepository : IRepository<Appointment>
{
    /// <summary>
    /// Returns an appointment with its <see cref="Appointment.LineItems"/> collection
    /// eagerly loaded. Returns <c>null</c> if the appointment does not exist.
    /// </summary>
    /// <param name="id">Appointment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<Appointment?> GetWithLineItemsAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns all appointments for the specified pet, ordered by scheduled date descending.
    /// </summary>
    /// <param name="petId">Pet identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<Appointment>> GetByPetIdAsync(Guid petId, CancellationToken ct = default);

    /// <summary>
    /// Returns all appointments with their <see cref="Appointment.LineItems"/> collection
    /// eagerly loaded, ordered by scheduled date descending.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<Appointment>> GetAllWithLineItemsAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns all appointments for the specified pet with their
    /// <see cref="Appointment.LineItems"/> collection eagerly loaded,
    /// ordered by scheduled date descending.
    /// </summary>
    /// <param name="petId">Pet identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<Appointment>> GetByPetIdWithLineItemsAsync(Guid petId, CancellationToken ct = default);
}
