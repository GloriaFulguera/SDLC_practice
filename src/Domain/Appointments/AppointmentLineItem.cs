using VeterinaryClinic.Domain.Common;

namespace VeterinaryClinic.Domain.Appointments;

/// <summary>
/// A single billable item (service or medication) attached to an appointment.
/// </summary>
/// <remarks>
/// <see cref="Amount"/> is a pure computed property (<see cref="UnitPrice"/> ×
/// <see cref="Quantity"/>) and is never stored as a separate database column.
/// </remarks>
public sealed class AppointmentLineItem : EntityBase
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    private AppointmentLineItem()
    {
        Description = string.Empty;
    }

    /// <summary>Creates a new line item for an appointment.</summary>
    /// <param name="appointmentId">FK to the owning <see cref="Appointment"/>.</param>
    /// <param name="description">Human-readable description of the service or medication.</param>
    /// <param name="type">Whether this is a service or medication charge.</param>
    /// <param name="unitPrice">Price per unit. Must be non-negative.</param>
    /// <param name="quantity">Number of units. Must be greater than zero.</param>
    public AppointmentLineItem(
        Guid appointmentId,
        string description,
        LineItemType type,
        decimal unitPrice,
        int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description, nameof(description));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity, nameof(quantity));
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice, nameof(unitPrice));

        AppointmentId = appointmentId;
        Description = description;
        Type = type;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    // ── Relationships ─────────────────────────────────────────────────────────
    public Guid AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    // ── Properties ────────────────────────────────────────────────────────────
    public string Description { get; set; }

    /// <summary>Whether the item is a service charge or a medication charge.</summary>
    public LineItemType Type { get; set; }

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    /// <summary>
    /// Total cost for this line item. Computed as <see cref="UnitPrice"/> ×
    /// <see cref="Quantity"/>; not persisted in the database.
    /// </summary>
    public decimal Amount => UnitPrice * Quantity;
}
