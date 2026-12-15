using VeterinaryClinic.Application.Audit.Dtos;
using VeterinaryClinic.Domain.Audit;

namespace VeterinaryClinic.Application.Audit;

/// <summary>
/// Implements read-only queries against the audit log via <see cref="IAuditLogRepository"/>.
/// </summary>
public sealed class AuditLogQueryService : IAuditLogQueryService
{
    private readonly IAuditLogRepository _repository;

    public AuditLogQueryService(IAuditLogRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuditLogResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var logs = await _repository.GetAllAsync(ct);
        return logs.Select(MapToResponse).ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuditLogResponse>> GetByAppointmentIdAsync(
        Guid appointmentId,
        CancellationToken ct = default)
    {
        var logs = await _repository.GetByAppointmentIdAsync(appointmentId, ct);
        return logs.Select(MapToResponse).ToList().AsReadOnly();
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static AuditLogResponse MapToResponse(AuditLog log) => new()
    {
        Id = log.Id,
        AppointmentId = log.AppointmentId,
        EntityType = log.EntityType,
        EntityId = log.EntityId,
        Action = log.Action,
        OldValue = log.OldValue,
        NewValue = log.NewValue,
        PerformedBy = log.PerformedBy,
        PerformedAt = log.PerformedAt,
        Notes = log.Notes
    };
}
