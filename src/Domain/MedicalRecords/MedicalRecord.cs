using VeterinaryClinic.Domain.Common;

namespace VeterinaryClinic.Domain.MedicalRecords;

/// <summary>
/// Captures the clinical record for a single appointment: anamnesis, diagnosis,
/// and the treatment plan prescribed by the veterinarian.
/// </summary>
public sealed class MedicalRecord : EntityBase
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    private MedicalRecord()
    {
        Anamnesis = string.Empty;
        Diagnosis = string.Empty;
        TreatmentPlan = string.Empty;
    }

    /// <summary>
    /// Creates a new medical record for the given appointment.
    /// </summary>
    /// <param name="appointmentId">FK to the appointment this record belongs to.</param>
    /// <param name="veterinarianId">FK to the <see cref="Users.User"/> who recorded the entry.</param>
    /// <param name="anamnesis">Patient history and reason for visit. Must not be empty.</param>
    /// <param name="diagnosis">Clinical diagnosis. Must not be empty.</param>
    /// <param name="treatmentPlan">Prescribed treatment plan. Must not be empty.</param>
    /// <param name="recordedAt">When the record was entered. Defaults to <see cref="DateTimeOffset.UtcNow"/>.</param>
    public MedicalRecord(
        Guid appointmentId,
        Guid veterinarianId,
        string anamnesis,
        string diagnosis,
        string treatmentPlan,
        DateTimeOffset? recordedAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(anamnesis, nameof(anamnesis));
        ArgumentException.ThrowIfNullOrWhiteSpace(diagnosis, nameof(diagnosis));
        ArgumentException.ThrowIfNullOrWhiteSpace(treatmentPlan, nameof(treatmentPlan));

        AppointmentId = appointmentId;
        VeterinarianId = veterinarianId;
        Anamnesis = anamnesis;
        Diagnosis = diagnosis;
        TreatmentPlan = treatmentPlan;
        RecordedAt = recordedAt ?? DateTimeOffset.UtcNow;
    }

    // ── Relationships ─────────────────────────────────────────────────────────
    /// <summary>FK to the appointment this record is associated with.</summary>
    public Guid AppointmentId { get; set; }

    /// <summary>FK to the veterinarian who authored the record.</summary>
    public Guid VeterinarianId { get; set; }

    // ── Clinical data ─────────────────────────────────────────────────────────
    /// <summary>Patient history and presenting complaint.</summary>
    public string Anamnesis { get; set; }

    /// <summary>Clinical diagnosis determined by the veterinarian.</summary>
    public string Diagnosis { get; set; }

    /// <summary>Treatment or management plan for the patient.</summary>
    public string TreatmentPlan { get; set; }

    /// <summary>Timestamp at which the record was entered.</summary>
    public DateTimeOffset RecordedAt { get; set; }
}
