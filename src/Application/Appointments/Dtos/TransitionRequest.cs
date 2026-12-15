using System.ComponentModel.DataAnnotations;
using VeterinaryClinic.Domain.Appointments;

namespace VeterinaryClinic.Application.Appointments.Dtos;

/// <summary>
/// Request body for the <c>POST /appointments/{id}/transition</c> endpoint.
/// </summary>
public sealed class TransitionRequest
{
    /// <summary>The desired target status for the appointment.</summary>
    [Required]
    public AppointmentStatus TargetStatus { get; init; }

    /// <summary>
    /// Required when <see cref="TargetStatus"/> is
    /// <see cref="AppointmentStatus.Cancelled"/>; ignored for all other transitions.
    /// </summary>
    [MaxLength(500)]
    public string? CancellationReason { get; init; }

    /// <summary>
    /// Outstanding unpaid amount for the appointment. Must be zero for the
    /// <see cref="AppointmentStatus.Paid"/> transition to succeed.
    /// Defaults to <c>0</c> when not provided.
    /// </summary>
    [Range(0, double.MaxValue, ErrorMessage = "PendingBalance must be non-negative.")]
    public decimal PendingBalance { get; init; }
}
