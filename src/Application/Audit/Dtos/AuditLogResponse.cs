namespace VeterinaryClinic.Application.Audit.Dtos;

/// <summary>
/// Read model returned by all AuditLog query endpoints.
/// </summary>
public sealed class AuditLogResponse
{
    public Guid Id { get; init; }

    /// <summary>The appointment this entry relates to, or <c>null</c> for non-appointment events.</summary>
    public Guid? AppointmentId { get; init; }

    /// <summary>Name of the entity type that was changed, e.g. <c>"Appointment"</c>.</summary>
    public string EntityType { get; init; } = string.Empty;

    /// <summary>Primary key of the entity that was changed.</summary>
    public Guid EntityId { get; init; }

    /// <summary>Short description of the action, e.g. <c>"StatusChange"</c> or <c>"AmountChange"</c>.</summary>
    public string Action { get; init; } = string.Empty;

    /// <summary>Serialised previous value, or <c>null</c> for insert operations.</summary>
    public string? OldValue { get; init; }

    /// <summary>Serialised new value after the change.</summary>
    public string NewValue { get; init; } = string.Empty;

    /// <summary>UserId of the user who performed the action.</summary>
    public Guid PerformedBy { get; init; }

    /// <summary>When the action was performed (UTC).</summary>
    public DateTimeOffset PerformedAt { get; init; }

    /// <summary>Optional free-text notes providing additional context.</summary>
    public string? Notes { get; init; }
}
