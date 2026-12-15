using VeterinaryClinic.Application.MedicalRecords.Dtos;

namespace VeterinaryClinic.Application.MedicalRecords;

/// <summary>
/// Application service for creating, reading, and updating medical records.
/// </summary>
public interface IMedicalRecordService
{
    /// <summary>
    /// Creates a new medical record for the specified appointment.
    /// </summary>
    /// <exception cref="KeyNotFoundException">Appointment not found.</exception>
    /// <exception cref="InvalidOperationException">
    /// Appointment is in <c>Closed</c> status, or a record already exists for this appointment.
    /// Maps to HTTP 422.
    /// </exception>
    Task<MedicalRecordResponse> CreateAsync(
        Guid appointmentId,
        CreateMedicalRecordRequest request,
        CancellationToken ct = default);

    /// <summary>
    /// Returns the medical record for the given appointment.
    /// </summary>
    /// <exception cref="KeyNotFoundException">No medical record found for the appointment. Maps to HTTP 404.</exception>
    Task<MedicalRecordResponse> GetByAppointmentIdAsync(Guid appointmentId, CancellationToken ct = default);

    /// <summary>
    /// Updates the medical record for the given appointment.
    /// Only non-null, non-whitespace values in the request are applied.
    /// </summary>
    /// <exception cref="KeyNotFoundException">Appointment or medical record not found. Maps to HTTP 404.</exception>
    /// <exception cref="InvalidOperationException">Appointment is in <c>Closed</c> status. Maps to HTTP 422.</exception>
    Task<MedicalRecordResponse> UpdateAsync(
        Guid appointmentId,
        UpdateMedicalRecordRequest request,
        CancellationToken ct = default);

    /// <summary>
    /// Returns all medical records for the specified pet across all appointments,
    /// ordered by recorded date descending.
    /// Records are returned even when the pet is soft-deleted (history is preserved).
    /// </summary>
    Task<IReadOnlyList<MedicalRecordResponse>> GetByPetIdAsync(Guid petId, CancellationToken ct = default);
}
