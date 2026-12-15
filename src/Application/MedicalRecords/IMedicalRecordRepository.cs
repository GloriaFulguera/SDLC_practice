using VeterinaryClinic.Application.Common;
using VeterinaryClinic.Domain.MedicalRecords;

namespace VeterinaryClinic.Application.MedicalRecords;

/// <summary>
/// Repository for <see cref="MedicalRecord"/> persistence and medical-record-specific queries.
/// </summary>
public interface IMedicalRecordRepository : IRepository<MedicalRecord>
{
    /// <summary>
    /// Returns the medical record for the given appointment, or <c>null</c> if none exists.
    /// </summary>
    /// <param name="appointmentId">Appointment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<MedicalRecord?> GetByAppointmentIdAsync(Guid appointmentId, CancellationToken ct = default);

    /// <summary>
    /// Returns all medical records for the specified pet across all appointments,
    /// ordered by <see cref="MedicalRecord.RecordedAt"/> descending.
    /// Results are returned even when the pet has been soft-deleted (history is preserved).
    /// </summary>
    /// <param name="petId">Pet identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<MedicalRecord>> GetByPetIdAsync(Guid petId, CancellationToken ct = default);
}
