using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Appointments.Dtos;

/// <summary>
/// Request payload for <c>POST /appointments</c>.
/// </summary>
public sealed class CreateAppointmentRequest
{
    /// <summary>Identifier of the pet to be seen.</summary>
    [Required]
    public Guid PetId { get; init; }

    /// <summary>Identifier of the veterinarian assigned to the appointment.</summary>
    [Required]
    public Guid VeterinarianId { get; init; }

    /// <summary>Date and time the appointment is booked for (UTC recommended).</summary>
    [Required]
    public DateTimeOffset ScheduledAt { get; init; }

    /// <summary>Optional free-text notes for the appointment.</summary>
    [MaxLength(1000)]
    public string? Notes { get; init; }
}
