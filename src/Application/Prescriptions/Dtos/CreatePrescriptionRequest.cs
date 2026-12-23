using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Prescriptions.Dtos;

/// <summary>
/// Request body for issuing a new prescription for an appointment.
/// The <c>PetId</c> is derived automatically from the appointment; only the
/// veterinarian who issues the prescription and the medication items need to be supplied.
/// </summary>
public sealed class CreatePrescriptionRequest
{
    /// <summary>Identifier of the veterinarian issuing the prescription.</summary>
    [Required]
    public Guid? VeterinarianId { get; init; }

    /// <summary>Optional free-text clinical notes or special instructions.</summary>
    [MaxLength(2000)]
    public string? Notes { get; init; }

    /// <summary>
    /// One or more medication items included in the prescription.
    /// At least one item is required.
    /// </summary>
    [Required]
    [MinLength(1, ErrorMessage = "At least one prescription item is required.")]
    public IReadOnlyList<CreatePrescriptionItemRequest> Items { get; init; }
        = Array.Empty<CreatePrescriptionItemRequest>();
}
