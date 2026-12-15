using VeterinaryClinic.Domain.Common;

namespace VeterinaryClinic.Domain.Audit;

/// <summary>
/// An immutable audit record capturing who changed what and when.
/// Every appointment status change and amount modification produces one entry.
/// </summary>
/// <remarks>
/// This entity is append-only: all audit fields are set via the constructor and
/// exposed through <c>init</c> accessors only. Use the <see cref="Create"/> factory
/// method for consistent construction.
/// </remarks>
public sealed class AuditLog : EntityBase
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    // EF Core requires a parameterless constructor to materialise entities from
    // the database. The private modifier prevents accidental use in domain code.
    private AuditLog()
    {
        EntityType = string.Empty;
        Action = string.Empty;
        NewValue = string.Empty;
    }

    /// <summary>
    /// Private constructor used by <see cref="Create"/>. All audit fields are
    /// immutable after construction.
    /// </summary>
    private AuditLog(
        Guid? appointmentId,
        string entityType,
        Guid entityId,
        string action,
        string? oldValue,
        string newValue,
        Guid performedBy,
        string? notes,
        DateTimeOffset performedAt)
    {
        AppointmentId = appointmentId;
        EntityType = entityType;
        EntityId = entityId;
        Action = action;
        OldValue = oldValue;
        NewValue = newValue;
        PerformedBy = performedBy;
        Notes = notes;
        PerformedAt = performedAt;
    }

    // ── Audit fields (immutable) ──────────────────────────────────────────────

    /// <summary>
    /// Optional reference to the appointment this entry relates to.
    /// Null for audit events that are not appointment-scoped.
    /// </summary>
    public Guid? AppointmentId { get; init; }

    /// <summary>
    /// Name of the entity type that was changed, e.g. <c>"Appointment"</c>.
    /// </summary>
    public string EntityType { get; init; }

    /// <summary>Primary key of the entity that was changed.</summary>
    public Guid EntityId { get; init; }

    /// <summary>
    /// Short description of the action performed, e.g. <c>"StatusChange"</c>
    /// or <c>"AmountChange"</c>.
    /// </summary>
    public string Action { get; init; }

    /// <summary>Serialised previous value, or <c>null</c> for insert operations.</summary>
    public string? OldValue { get; init; }

    /// <summary>Serialised new value after the change.</summary>
    public string NewValue { get; init; }

    /// <summary>UserId of the user who performed the action.</summary>
    public Guid PerformedBy { get; init; }

    /// <summary>When the action was performed (UTC).</summary>
    public DateTimeOffset PerformedAt { get; init; }

    /// <summary>Optional free-text notes providing additional context.</summary>
    public string? Notes { get; init; }

    // ── Factory method ────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a new audit log entry for an appointment-scoped event.
    /// </summary>
    /// <param name="appointmentId">The appointment the event relates to.</param>
    /// <param name="action">Short action identifier, e.g. <c>"StatusChange"</c>.</param>
    /// <param name="oldValue">Previous value (may be <c>null</c>).</param>
    /// <param name="newValue">New value after the change.</param>
    /// <param name="performedBy">UserId of the actor.</param>
    /// <param name="entityType">Entity type name. Defaults to <c>"Appointment"</c>.</param>
    /// <param name="notes">Optional extra context.</param>
    /// <returns>A fully constructed, immutable <see cref="AuditLog"/> entry.</returns>
    public static AuditLog Create(
        Guid appointmentId,
        string action,
        string? oldValue,
        string newValue,
        Guid performedBy,
        string entityType = "Appointment",
        string? notes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action, nameof(action));
        ArgumentException.ThrowIfNullOrWhiteSpace(newValue, nameof(newValue));
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType, nameof(entityType));

        return new AuditLog(
            appointmentId: appointmentId,
            entityType: entityType,
            entityId: appointmentId,
            action: action,
            oldValue: oldValue,
            newValue: newValue,
            performedBy: performedBy,
            notes: notes,
            performedAt: DateTimeOffset.UtcNow);
    }

    /// <summary>
    /// Creates a new audit log entry for a non-appointment-scoped event.
    /// </summary>
    /// <param name="entityType">Name of the entity type being audited.</param>
    /// <param name="entityId">Primary key of the entity being audited.</param>
    /// <param name="action">Short action identifier.</param>
    /// <param name="oldValue">Previous value (may be <c>null</c>).</param>
    /// <param name="newValue">New value after the change.</param>
    /// <param name="performedBy">UserId of the actor.</param>
    /// <param name="notes">Optional extra context.</param>
    /// <returns>A fully constructed, immutable <see cref="AuditLog"/> entry.</returns>
    public static AuditLog CreateGeneric(
        string entityType,
        Guid entityId,
        string action,
        string? oldValue,
        string newValue,
        Guid performedBy,
        string? notes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType, nameof(entityType));
        ArgumentException.ThrowIfNullOrWhiteSpace(action, nameof(action));
        ArgumentException.ThrowIfNullOrWhiteSpace(newValue, nameof(newValue));

        return new AuditLog(
            appointmentId: null,
            entityType: entityType,
            entityId: entityId,
            action: action,
            oldValue: oldValue,
            newValue: newValue,
            performedBy: performedBy,
            notes: notes,
            performedAt: DateTimeOffset.UtcNow);
    }
}
