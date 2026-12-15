using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Application.Pets;
using VeterinaryClinic.Domain.Appointments;

namespace VeterinaryClinic.Application.Appointments;

/// <summary>
/// Handles Appointment creation and read operations.
/// State transitions are handled by <c>AppointmentStateMachine</c> wired in Increment 13.
/// </summary>
public sealed class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPetRepository _petRepository;

    public AppointmentService(
        IAppointmentRepository appointmentRepository,
        IPetRepository petRepository)
    {
        ArgumentNullException.ThrowIfNull(appointmentRepository);
        ArgumentNullException.ThrowIfNull(petRepository);
        _appointmentRepository = appointmentRepository;
        _petRepository = petRepository;
    }

    /// <inheritdoc />
    public async Task<AppointmentResponse> CreateAsync(
        CreateAppointmentRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Validate that the pet exists and is not soft-deleted.
        // The global EF Core query filter on Pet excludes soft-deleted rows, so a null
        // return here covers both "pet never existed" and "pet is soft-deleted".
        // Both cases are reported as 422: the caller is providing a PetId that cannot
        // be used for scheduling, which is a business-rule violation.
        var pet = await _petRepository.GetByIdAsync(request.PetId, ct);
        if (pet is null)
        {
            throw new InvalidOperationException(
                $"Pet with Id '{request.PetId}' is not available for scheduling. " +
                "It may not exist or may have been deleted.");
        }

        var appointment = new Appointment(
            request.PetId,
            request.VeterinarianId,
            request.ScheduledAt,
            request.Notes);

        await _appointmentRepository.AddAsync(appointment, ct);

        return MapToResponse(appointment);
    }

    /// <inheritdoc />
    public async Task<AppointmentResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var appointment = await _appointmentRepository.GetWithLineItemsAsync(id, ct);

        if (appointment is null)
            throw new KeyNotFoundException($"Appointment with Id '{id}' was not found.");

        return MapToResponse(appointment);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppointmentResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var appointments = await _appointmentRepository.GetAllWithLineItemsAsync(ct);
        return appointments.Select(MapToResponse).ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppointmentResponse>> GetByPetIdAsync(
        Guid petId,
        CancellationToken ct = default)
    {
        var appointments = await _appointmentRepository.GetByPetIdWithLineItemsAsync(petId, ct);
        return appointments.Select(MapToResponse).ToList().AsReadOnly();
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static AppointmentResponse MapToResponse(Appointment appointment) => new()
    {
        Id = appointment.Id,
        PetId = appointment.PetId,
        VeterinarianId = appointment.VeterinarianId,
        ScheduledAt = appointment.ScheduledAt,
        Status = appointment.Status.ToString(),
        CancellationReason = appointment.CancellationReason,
        Notes = appointment.Notes,
        LineItems = appointment.LineItems
            .Select(li => new LineItemResponse
            {
                Id = li.Id,
                Description = li.Description,
                Type = li.Type.ToString(),
                UnitPrice = li.UnitPrice,
                Quantity = li.Quantity,
                Amount = li.Amount
            })
            .ToList()
            .AsReadOnly(),
        TotalAmount = appointment.TotalAmount,
        CreatedAt = appointment.CreatedAt,
        UpdatedAt = appointment.UpdatedAt
    };
}
