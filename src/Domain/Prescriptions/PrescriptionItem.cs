using VeterinaryClinic.Domain.Common;

namespace VeterinaryClinic.Domain.Prescriptions;

/// <summary>
/// A single medication entry within a <see cref="Prescription"/>,
/// specifying the drug name, dosage, administration frequency, and duration.
/// </summary>
public sealed class PrescriptionItem : EntityBase
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    private PrescriptionItem()
    {
        MedicationName = string.Empty;
        Dosage = string.Empty;
        Frequency = string.Empty;
    }

    /// <summary>
    /// Creates a new prescription item.
    /// </summary>
    /// <param name="prescriptionId">FK to the owning <see cref="Prescription"/>.</param>
    /// <param name="medicationName">Name of the medication. Must not be empty.</param>
    /// <param name="dosage">Dosage per administration (e.g. "10 mg"). Must not be empty.</param>
    /// <param name="frequency">How often the medication is administered (e.g. "twice daily"). Must not be empty.</param>
    /// <param name="durationDays">Number of days the medication course lasts. Must be greater than zero.</param>
    public PrescriptionItem(
        Guid prescriptionId,
        string medicationName,
        string dosage,
        string frequency,
        int durationDays)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(medicationName, nameof(medicationName));
        ArgumentException.ThrowIfNullOrWhiteSpace(dosage, nameof(dosage));
        ArgumentException.ThrowIfNullOrWhiteSpace(frequency, nameof(frequency));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationDays, nameof(durationDays));

        PrescriptionId = prescriptionId;
        MedicationName = medicationName;
        Dosage = dosage;
        Frequency = frequency;
        DurationDays = durationDays;
    }

    // ── Relationships ─────────────────────────────────────────────────────────
    /// <summary>FK to the prescription that owns this item.</summary>
    public Guid PrescriptionId { get; set; }

    /// <summary>Navigation property back to the owning prescription.</summary>
    public Prescription? Prescription { get; set; }

    // ── Medication details ────────────────────────────────────────────────────
    /// <summary>Name of the medication being prescribed.</summary>
    public string MedicationName { get; set; }

    /// <summary>Dosage per administration, e.g. "10 mg" or "1 tablet".</summary>
    public string Dosage { get; set; }

    /// <summary>Administration frequency, e.g. "twice daily" or "every 8 hours".</summary>
    public string Frequency { get; set; }

    /// <summary>Duration of the medication course in days.</summary>
    public int DurationDays { get; set; }
}
