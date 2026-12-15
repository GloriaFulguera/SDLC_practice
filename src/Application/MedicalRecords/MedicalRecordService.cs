using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Application.MedicalRecords.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.MedicalRecords;

namespace VeterinaryClinic.Application.MedicalRecords;

/// <summary>
/// Handles medical record creation, retrieval, and updates.
/// Appointment status is checked before any write operation to enforce the
/// business rule that <c>Closed</c> appointments may not be edited.
/// </summary>
public sealed class MedicalRecordService : IMedicalRecordService
{
    private readonly IMedicalRecordRepository _medicalRecordRepository;
    private readonly IAppointmentRepository _appointmentRepository;

    public MedicalRecordService(
        IMedicalRecordRepository medicalRecordRepository,
        IAppointmentRepository appointmentRepository)
    {
        ArgumentNullException.ThrowIfNull(medicalRecordRepository);
        ArgumentNullException.ThrowIfNull(appointmentRepository);
        _medicalRecordRepository = medicalRecordRepository;
        _appointmentRepository = appointmentRepository;
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<MedicalRecordResponse> CreateAsync(
        Guid appointmentId,
        CreateMedicalRecordRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var appointment = await _appointmentRepository.GetByIdAsync(appointmentId, ct)
            ?? throw new KeyNotFoundException($"Appointment with Id '{appointmentId}' was not found.");

        if (appointment.Status == AppointmentStatus.Closed)
            throw new InvalidOperationException(
                "Cannot create a medical record for a Closed appointment.");

        var existing = await _medicalRecordRepository.GetByAppointmentIdAsync(appointmentId, ct);
        if (existing is not null)
            throw new InvalidOperationException(
                $"A medical record already exists for appointment '{appointmentId}'. Use PUT to update it.");

        var record = new MedicalRecord(
            appointmentId,
            request.VeterinarianId,
            request.Anamnesis,
            request.Diagnosis,
            request.TreatmentPlan);

        await _medicalRecordRepository.AddAsync(record, ct);

        return MapToResponse(record);
    }

    // ── GetByAppointmentIdAsync ───────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<MedicalRecordResponse> GetByAppointmentIdAsync(
        Guid appointmentId,
        CancellationToken ct = default)
    {
        var record = await _medicalRecordRepository.GetByAppointmentIdAsync(appointmentId, ct)
            ?? throw new KeyNotFoundException(
                $"No medical record found for appointment '{appointmentId}'.");

        return MapToResponse(record);
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<MedicalRecordResponse> UpdateAsync(
        Guid appointmentId,
        UpdateMedicalRecordRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var appointment = await _appointmentRepository.GetByIdAsync(appointmentId, ct)
            ?? throw new KeyNotFoundException($"Appointment with Id '{appointmentId}' was not found.");

        if (appointment.Status == AppointmentStatus.Closed)
            throw new InvalidOperationException(
                "Cannot update a medical record for a Closed appointment.");

        var record = await _medicalRecordRepository.GetByAppointmentIdAsync(appointmentId, ct)
            ?? throw new KeyNotFoundException(
                $"No medical record found for appointment '{appointmentId}'.");

        if (!string.IsNullOrWhiteSpace(request.Anamnesis))
            record.Anamnesis = request.Anamnesis;

        if (!string.IsNullOrWhiteSpace(request.Diagnosis))
            record.Diagnosis = request.Diagnosis;

        if (!string.IsNullOrWhiteSpace(request.TreatmentPlan))
            record.TreatmentPlan = request.TreatmentPlan;

        await _medicalRecordRepository.UpdateAsync(record, ct);

        return MapToResponse(record);
    }

    // ── GetByPetIdAsync ───────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<IReadOnlyList<MedicalRecordResponse>> GetByPetIdAsync(
        Guid petId,
        CancellationToken ct = default)
    {
        var records = await _medicalRecordRepository.GetByPetIdAsync(petId, ct);
        return records.Select(MapToResponse).ToList().AsReadOnly();
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static MedicalRecordResponse MapToResponse(MedicalRecord record) => new()
    {
        Id = record.Id,
        AppointmentId = record.AppointmentId,
        VeterinarianId = record.VeterinarianId,
        Anamnesis = record.Anamnesis,
        Diagnosis = record.Diagnosis,
        TreatmentPlan = record.TreatmentPlan,
        RecordedAt = record.RecordedAt,
        CreatedAt = record.CreatedAt,
        UpdatedAt = record.UpdatedAt
    };
}
