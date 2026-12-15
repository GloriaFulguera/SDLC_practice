using VeterinaryClinic.Application.Common;
using VeterinaryClinic.Domain.Prescriptions;

namespace VeterinaryClinic.Application.Prescriptions;

/// <summary>
/// Repository for <see cref="Prescription"/> persistence and prescription-specific queries.
/// </summary>
public interface IPrescriptionRepository : IRepository<Prescription>
{
    /// <summary>
    /// Returns a prescription with its <see cref="Prescription.Items"/> collection
    /// eagerly loaded, or <c>null</c> if not found.
    /// </summary>
    /// <param name="id">Prescription identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<Prescription?> GetByIdWithItemsAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns all prescriptions for the specified appointment with their
    /// <see cref="Prescription.Items"/> collections eagerly loaded,
    /// ordered by <see cref="Prescription.IssuedAt"/> descending.
    /// </summary>
    /// <param name="appointmentId">Appointment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<Prescription>> GetByAppointmentIdWithItemsAsync(
        Guid appointmentId,
        CancellationToken ct = default);
}
