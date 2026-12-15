namespace VeterinaryClinic.Application.Appointments.Dtos;

/// <summary>
/// Read model returned by all Appointment endpoints.
/// <para>
/// <see cref="LineItems"/> is always populated (may be empty when no services have been
/// added yet). <see cref="TotalAmount"/> is the sum of all line-item amounts.
/// </para>
/// <para>
/// This response also serves as the implicit invoice for MVP:
/// <c>GET /appointments/{id}</c> returns <see cref="LineItems"/> and
/// <see cref="TotalAmount"/> without a separate invoice endpoint.
/// </para>
/// </summary>
public sealed class AppointmentResponse
{
    public Guid Id { get; init; }

    public Guid PetId { get; init; }

    public Guid VeterinarianId { get; init; }

    /// <summary>Scheduled date and time for the appointment.</summary>
    public DateTimeOffset ScheduledAt { get; init; }

    /// <summary>
    /// Current lifecycle status as a string (e.g., "Scheduled", "InProgress").
    /// Using the enum name rather than the integer value for readability.
    /// </summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Populated only when <see cref="Status"/> is "Cancelled".</summary>
    public string? CancellationReason { get; init; }

    public string Notes { get; init; } = string.Empty;

    /// <summary>All billable line items attached to this appointment.</summary>
    public IReadOnlyList<LineItemResponse> LineItems { get; init; } = Array.Empty<LineItemResponse>();

    /// <summary>Sum of all <see cref="LineItemResponse.Amount"/> values.</summary>
    public decimal TotalAmount { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}
