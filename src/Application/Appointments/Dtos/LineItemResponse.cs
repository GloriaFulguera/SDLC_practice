namespace VeterinaryClinic.Application.Appointments.Dtos;

/// <summary>
/// Read model for a single <c>AppointmentLineItem</c> entry within an appointment response.
/// </summary>
public sealed class LineItemResponse
{
    public Guid Id { get; init; }

    /// <summary>Human-readable description of the service or medication.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Category — "Service" or "Medication".</summary>
    public string Type { get; init; } = string.Empty;

    public decimal UnitPrice { get; init; }

    public int Quantity { get; init; }

    /// <summary>Computed total: <see cref="UnitPrice"/> × <see cref="Quantity"/>.</summary>
    public decimal Amount { get; init; }
}
