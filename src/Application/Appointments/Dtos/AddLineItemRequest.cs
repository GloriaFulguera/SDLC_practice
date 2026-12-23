using System.ComponentModel.DataAnnotations;
using VeterinaryClinic.Domain.Appointments;

namespace VeterinaryClinic.Application.Appointments.Dtos;

/// <summary>
/// Request body for the <c>POST /appointments/{id}/line-items</c> endpoint.
/// </summary>
public sealed class AddLineItemRequest
{
    /// <summary>Human-readable description of the service or medication.</summary>
    [Required]
    [MaxLength(500)]
    public string Description { get; init; } = string.Empty;

    /// <summary>Whether this item is a service charge or a medication charge.</summary>
    [Required]
    [EnumDataType(typeof(LineItemType), ErrorMessage = "Type must be a valid value (1 = Service, 2 = Medication).")]
    public LineItemType Type { get; init; }

    /// <summary>Price per unit. Must be non-negative.</summary>
    [Required]
    [Range(0, double.MaxValue, ErrorMessage = "UnitPrice must be non-negative.")]
    public decimal UnitPrice { get; init; }

    /// <summary>Number of units. Must be greater than zero.</summary>
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; init; }
}
