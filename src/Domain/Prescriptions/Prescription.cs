using VeterinaryClinic.Domain.Common;

namespace VeterinaryClinic.Domain.Prescriptions;

/// <summary>
/// A prescription issued by a veterinarian for a pet during an appointment.
/// A prescription aggregates one or more <see cref="PrescriptionItem"/> entries
/// that specify the medications, dosages, and durations.
/// </summary>
public sealed class Prescription : EntityBase
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    private Prescription()
    {
        Notes = string.Empty;
    }

    /// <summary>
    /// Creates a new prescription linked to an appointment.
    /// </summary>
    /// <param name="appointmentId">FK to the appointment during which the prescription was issued.</param>
    /// <param name="petId">FK to the pet for which the prescription is intended.</param>
    /// <param name="veterinarianId">FK to the veterinarian who issued the prescription.</param>
    /// <param name="notes">Optional free-text clinical notes.</param>
    /// <param name="issuedAt">Issue timestamp. Defaults to <see cref="DateTimeOffset.UtcNow"/>.</param>
    public Prescription(
        Guid appointmentId,
        Guid petId,
        Guid veterinarianId,
        string? notes = null,
        DateTimeOffset? issuedAt = null)
    {
        AppointmentId = appointmentId;
        PetId = petId;
        VeterinarianId = veterinarianId;
        Notes = notes ?? string.Empty;
        IssuedAt = issuedAt ?? DateTimeOffset.UtcNow;
    }

    // ── Relationships ─────────────────────────────────────────────────────────
    /// <summary>FK to the appointment this prescription was issued during.</summary>
    public Guid AppointmentId { get; set; }

    /// <summary>FK to the pet this prescription is for.</summary>
    public Guid PetId { get; set; }

    /// <summary>FK to the veterinarian who issued the prescription.</summary>
    public Guid VeterinarianId { get; set; }

    // ── Prescription data ─────────────────────────────────────────────────────
    /// <summary>Optional clinical notes or special instructions.</summary>
    public string Notes { get; set; }

    /// <summary>When the prescription was issued.</summary>
    public DateTimeOffset IssuedAt { get; set; }

    // ── Navigation ────────────────────────────────────────────────────────────
    /// <summary>Individual medication entries that make up this prescription.</summary>
    public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
}
