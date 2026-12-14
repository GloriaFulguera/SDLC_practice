using VeterinaryClinic.Domain.Common;
using VeterinaryClinic.Domain.Pets;
using VeterinaryClinic.Domain.Users;

namespace VeterinaryClinic.Domain.Appointments;

/// <summary>
/// Aggregate root for the appointment lifecycle.
/// </summary>
/// <remarks>
/// Financial totals are recomputed on-the-fly from <see cref="LineItems"/> and are
/// never stored as a separate database column. Call <see cref="Recalculate"/> after
/// mutating line items to update <see cref="EntityBase.UpdatedAt"/> so that
/// optimistic-concurrency checks and audit timestamps reflect the change.
/// </remarks>
public sealed class Appointment : EntityBase
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    private Appointment()
    {
        Notes = string.Empty;
    }

    /// <summary>
    /// Creates a new appointment in the <see cref="AppointmentStatus.Scheduled"/> state.
    /// </summary>
    /// <param name="petId">FK to the pet being seen.</param>
    /// <param name="veterinarianId">FK to the assigned veterinarian (<see cref="User"/>).</param>
    /// <param name="scheduledAt">Date and time the appointment is booked for.</param>
    /// <param name="notes">Optional free-text notes.</param>
    public Appointment(Guid petId, Guid veterinarianId, DateTimeOffset scheduledAt, string? notes = null)
    {
        PetId = petId;
        VeterinarianId = veterinarianId;
        ScheduledAt = scheduledAt;
        Status = AppointmentStatus.Scheduled;
        Notes = notes ?? string.Empty;
    }

    // ── Relationships ─────────────────────────────────────────────────────────
    public Guid PetId { get; set; }
    public Pet? Pet { get; set; }

    public Guid VeterinarianId { get; set; }

    /// <summary>Assigned veterinarian. Navigation property to <see cref="User"/>.</summary>
    public User? Veterinarian { get; set; }

    // ── Appointment data ──────────────────────────────────────────────────────
    public DateTimeOffset ScheduledAt { get; set; }

    /// <summary>Current lifecycle status. Transitions are managed by the state machine service.</summary>
    public AppointmentStatus Status { get; set; }

    /// <summary>
    /// Mandatory when <see cref="Status"/> is <see cref="AppointmentStatus.Cancelled"/>.
    /// Null for all other statuses.
    /// </summary>
    public string? CancellationReason { get; set; }

    public string Notes { get; set; }

    // ── Line items ────────────────────────────────────────────────────────────
    public ICollection<AppointmentLineItem> LineItems { get; set; } = new List<AppointmentLineItem>();

    /// <summary>
    /// Total bill amount. Computed as the sum of all <see cref="AppointmentLineItem.Amount"/>
    /// values in <see cref="LineItems"/>. Not persisted in the database.
    /// </summary>
    public decimal TotalAmount => LineItems.Sum(li => li.Amount);

    /// <summary>
    /// Stamps <see cref="EntityBase.UpdatedAt"/> to signal that the aggregate has
    /// changed after a line-item addition or removal. The <see cref="TotalAmount"/>
    /// computed property always reflects the current collection state; this method
    /// exists solely to persist the "last-changed" timestamp.
    /// </summary>
    public void Recalculate()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
