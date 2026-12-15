using VeterinaryClinic.Domain.Audit;

namespace VeterinaryClinic.Application.Audit;

/// <summary>
/// Writes <see cref="AuditLog"/> entries via <see cref="IAuditLogRepository"/>.
/// </summary>
public sealed class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _repository;

    public AuditLogService(IAuditLogRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task LogStatusChangeAsync(
        Guid appointmentId,
        string oldStatus,
        string newStatus,
        Guid performedBy,
        CancellationToken ct = default)
    {
        var entry = AuditLog.Create(
            appointmentId: appointmentId,
            action: "StatusChange",
            oldValue: oldStatus,
            newValue: newStatus,
            performedBy: performedBy);

        await _repository.AddAsync(entry, ct);
    }

    /// <inheritdoc />
    public async Task LogAmountChangeAsync(
        Guid appointmentId,
        string oldAmount,
        string newAmount,
        Guid performedBy,
        CancellationToken ct = default)
    {
        var entry = AuditLog.Create(
            appointmentId: appointmentId,
            action: "AmountChange",
            oldValue: oldAmount,
            newValue: newAmount,
            performedBy: performedBy);

        await _repository.AddAsync(entry, ct);
    }
}
