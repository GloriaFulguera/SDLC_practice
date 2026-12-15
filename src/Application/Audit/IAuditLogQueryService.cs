using VeterinaryClinic.Application.Audit.Dtos;

namespace VeterinaryClinic.Application.Audit;

/// <summary>
/// Read-only query service for <see cref="Domain.Audit.AuditLog"/> entries.
/// Separated from <see cref="IAuditLogService"/> (the write-only service) to enforce
/// Command-Query Separation and keep the read path dependency-free.
/// </summary>
public interface IAuditLogQueryService
{
    /// <summary>
    /// Returns all audit log entries in the system ordered by
    /// <c>PerformedAt</c> descending (newest first).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<AuditLogResponse>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns all audit log entries related to a specific appointment,
    /// ordered by <c>PerformedAt</c> ascending (chronological).
    /// </summary>
    /// <param name="appointmentId">The appointment to filter by.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<AuditLogResponse>> GetByAppointmentIdAsync(
        Guid appointmentId,
        CancellationToken ct = default);
}
