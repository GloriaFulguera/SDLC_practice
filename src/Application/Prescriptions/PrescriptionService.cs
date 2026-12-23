using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Application.Prescriptions.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Prescriptions;

namespace VeterinaryClinic.Application.Prescriptions;

/// <summary>
/// Handles prescription creation and retrieval.
/// Appointment status is checked before any write operation to enforce the
/// business rule that <c>Closed</c> appointments may not be edited.
/// </summary>
public sealed class PrescriptionService : IPrescriptionService
{
    private readonly IPrescriptionRepository _prescriptionRepository;
    private readonly IAppointmentRepository _appointmentRepository;

    public PrescriptionService(
        IPrescriptionRepository prescriptionRepository,
        IAppointmentRepository appointmentRepository)
    {
        ArgumentNullException.ThrowIfNull(prescriptionRepository);
        ArgumentNullException.ThrowIfNull(appointmentRepository);
        _prescriptionRepository = prescriptionRepository;
        _appointmentRepository = appointmentRepository;
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<PrescriptionResponse> CreateAsync(
        Guid appointmentId,
        CreatePrescriptionRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.VeterinarianId is null || request.VeterinarianId.Value == Guid.Empty)
            throw new ArgumentException("VeterinarianId must be a non-empty GUID.", nameof(request));

        var appointment = await _appointmentRepository.GetByIdAsync(appointmentId, ct)
            ?? throw new KeyNotFoundException($"Appointment with Id '{appointmentId}' was not found.");

        if (appointment.Status == AppointmentStatus.Closed)
            throw new InvalidOperationException(
                "Cannot issue a prescription for a Closed appointment.");

        var prescription = new Prescription(
            appointmentId,
            appointment.PetId,
            request.VeterinarianId.Value,
            request.Notes);

        foreach (var itemRequest in request.Items)
        {
            var item = new PrescriptionItem(
                prescription.Id,
                itemRequest.MedicationName,
                itemRequest.Dosage,
                itemRequest.Frequency,
                itemRequest.DurationDays);

            prescription.Items.Add(item);
        }

        await _prescriptionRepository.AddAsync(prescription, ct);

        return MapToResponse(prescription);
    }

    // ── GetByAppointmentIdAsync ───────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<IReadOnlyList<PrescriptionResponse>> GetByAppointmentIdAsync(
        Guid appointmentId,
        CancellationToken ct = default)
    {
        var prescriptions = await _prescriptionRepository.GetByAppointmentIdWithItemsAsync(appointmentId, ct);
        return prescriptions.Select(MapToResponse).ToList().AsReadOnly();
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static PrescriptionResponse MapToResponse(Prescription prescription) => new()
    {
        Id = prescription.Id,
        AppointmentId = prescription.AppointmentId,
        PetId = prescription.PetId,
        VeterinarianId = prescription.VeterinarianId,
        Notes = prescription.Notes,
        IssuedAt = prescription.IssuedAt,
        Items = prescription.Items
            .Select(i => new PrescriptionItemResponse
            {
                Id = i.Id,
                MedicationName = i.MedicationName,
                Dosage = i.Dosage,
                Frequency = i.Frequency,
                DurationDays = i.DurationDays
            })
            .ToList()
            .AsReadOnly(),
        CreatedAt = prescription.CreatedAt,
        UpdatedAt = prescription.UpdatedAt
    };
}
