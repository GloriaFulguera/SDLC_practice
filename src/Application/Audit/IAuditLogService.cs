namespace VeterinaryClinic.Application.Audit;

/// <summary>
/// Application-layer service for writing audit log entries.
/// Encapsulates the construction of <see cref="Domain.Audit.AuditLog"/> records and delegates
/// persistence to <see cref="IAuditLogRepository"/>.
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// Records an appointment status change in the audit log.
    /// Action is set to <c>"StatusChange"</c>.
    /// </summary>
    /// <param name="appointmentId">The appointment that was transitioned.</param>
    /// <param name="oldStatus">The status name before the transition.</param>
    /// <param name="newStatus">The status name after the transition.</param>
    /// <param name="performedBy">The UserId of the user who initiated the transition.</param>
    /// <param name="ct">Cancellation token.</param>
    Task LogStatusChangeAsync(
        Guid appointmentId,
        string oldStatus,
        string newStatus,
        Guid performedBy,
        CancellationToken ct = default);

    /// <summary>
    /// Records an appointment total-amount change in the audit log.
    /// Action is set to <c>"AmountChange"</c>.
    /// </summary>
    /// <param name="appointmentId">The appointment whose total changed.</param>
    /// <param name="oldAmount">String representation of the previous total.</param>
    /// <param name="newAmount">String representation of the new total.</param>
    /// <param name="performedBy">The UserId of the user who made the change.</param>
    /// <param name="ct">Cancellation token.</param>
    Task LogAmountChangeAsync(
        Guid appointmentId,
        string oldAmount,
        string newAmount,
        Guid performedBy,
        CancellationToken ct = default);
}
