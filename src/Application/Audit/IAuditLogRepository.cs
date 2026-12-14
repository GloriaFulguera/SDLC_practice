using VeterinaryClinic.Domain.Audit;

namespace VeterinaryClinic.Application.Audit;

/// <summary>
/// Append-only repository for <see cref="AuditLog"/> entries.
/// No update or delete operations are exposed; audit logs are immutable once written.
/// </summary>
public interface IAuditLogRepository
{
    /// <summary>Persists a new audit log entry.</summary>
    Task AddAsync(AuditLog auditLog, CancellationToken ct = default);

    /// <summary>
    /// Returns all audit log entries related to a specific appointment,
    /// ordered by <see cref="AuditLog.PerformedAt"/> ascending.
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetByAppointmentIdAsync(Guid appointmentId, CancellationToken ct = default);

    /// <summary>
    /// Returns all audit log entries in the system ordered by
    /// <see cref="AuditLog.PerformedAt"/> descending (newest first).
    /// </summary>
    Task<IReadOnlyList<AuditLog>> GetAllAsync(CancellationToken ct = default);
}
