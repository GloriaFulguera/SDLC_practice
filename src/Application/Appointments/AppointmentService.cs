using System.Globalization;
using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Application.Audit;
using VeterinaryClinic.Application.Pets;
using VeterinaryClinic.Domain.Appointments;

namespace VeterinaryClinic.Application.Appointments;

/// <summary>
/// Handles Appointment CRUD, state transitions, and line-item management.
/// All status transitions are delegated to <see cref="IAppointmentStateMachine"/>.
/// Every status and amount change is recorded via <see cref="IAuditLogService"/>.
/// </summary>
public sealed class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPetRepository _petRepository;
    private readonly IAppointmentStateMachine _stateMachine;
    private readonly IAuditLogService _auditLogService;

    // ── Rollback target map (mirrors the state machine's RollbackTransitions) ──
    // The service computes the rollback target here so it can pass it to the
    // generic Transition method. This mapping is intentionally kept in sync with
    // AppointmentStateMachine.RollbackTransitions.
    private static readonly IReadOnlyDictionary<AppointmentStatus, AppointmentStatus> RollbackTargets =
        new Dictionary<AppointmentStatus, AppointmentStatus>
        {
            [AppointmentStatus.Paid]      = AppointmentStatus.Ready,
            [AppointmentStatus.Ready]     = AppointmentStatus.InProgress,
            [AppointmentStatus.InProgress] = AppointmentStatus.CheckedIn,
            [AppointmentStatus.CheckedIn] = AppointmentStatus.Scheduled,
        };

    public AppointmentService(
        IAppointmentRepository appointmentRepository,
        IPetRepository petRepository,
        IAppointmentStateMachine stateMachine,
        IAuditLogService auditLogService)
    {
        ArgumentNullException.ThrowIfNull(appointmentRepository);
        ArgumentNullException.ThrowIfNull(petRepository);
        ArgumentNullException.ThrowIfNull(stateMachine);
        ArgumentNullException.ThrowIfNull(auditLogService);
        _appointmentRepository = appointmentRepository;
        _petRepository = petRepository;
        _stateMachine = stateMachine;
        _auditLogService = auditLogService;
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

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

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<AppointmentResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var appointment = await _appointmentRepository.GetWithLineItemsAsync(id, ct);

        if (appointment is null)
            throw new KeyNotFoundException($"Appointment with Id '{id}' was not found.");

        return MapToResponse(appointment);
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppointmentResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var appointments = await _appointmentRepository.GetAllWithLineItemsAsync(ct);
        return appointments.Select(MapToResponse).ToList().AsReadOnly();
    }

    // ── GetByPetIdAsync ───────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppointmentResponse>> GetByPetIdAsync(
        Guid petId,
        CancellationToken ct = default)
    {
        var appointments = await _appointmentRepository.GetByPetIdWithLineItemsAsync(petId, ct);
        return appointments.Select(MapToResponse).ToList().AsReadOnly();
    }

    // ── TransitionAsync ───────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<AppointmentResponse> TransitionAsync(
        Guid id,
        TransitionRequest request,
        Guid userId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var appointment = await _appointmentRepository.GetWithLineItemsAsync(id, ct)
            ?? throw new KeyNotFoundException($"Appointment with Id '{id}' was not found.");

        var oldStatus = appointment.Status.ToString();

        var result = _stateMachine.Transition(
            appointment,
            request.TargetStatus,
            isAdmin,
            request.PendingBalance,
            request.CancellationReason);

        if (!result.IsSuccess)
            throw new InvalidOperationException(result.ErrorMessage!);

        await _appointmentRepository.UpdateAsync(appointment, ct);

        await _auditLogService.LogStatusChangeAsync(
            appointmentId: appointment.Id,
            oldStatus: oldStatus,
            newStatus: appointment.Status.ToString(),
            performedBy: userId,
            ct: ct);

        return MapToResponse(appointment);
    }

    // ── RollbackAsync ─────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<AppointmentResponse> RollbackAsync(
        Guid id,
        Guid userId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        // Defense-in-depth: guard even though the controller already enforces Admin role.
        if (!isAdmin)
            throw new UnauthorizedAccessException(
                "Only a user with the Admin role may perform a rollback.");

        var appointment = await _appointmentRepository.GetWithLineItemsAsync(id, ct)
            ?? throw new KeyNotFoundException($"Appointment with Id '{id}' was not found.");

        if (!RollbackTargets.TryGetValue(appointment.Status, out var target))
            throw new InvalidOperationException(
                $"Rollback is not permitted from status '{appointment.Status}'.");

        var oldStatus = appointment.Status.ToString();

        var result = _stateMachine.Transition(
            appointment,
            target,
            isAdmin: true,
            pendingBalance: 0,
            cancellationReason: null);

        if (!result.IsSuccess)
            throw new InvalidOperationException(result.ErrorMessage!);

        await _appointmentRepository.UpdateAsync(appointment, ct);

        await _auditLogService.LogStatusChangeAsync(
            appointmentId: appointment.Id,
            oldStatus: oldStatus,
            newStatus: appointment.Status.ToString(),
            performedBy: userId,
            ct: ct);

        return MapToResponse(appointment);
    }

    // ── AddLineItemAsync ──────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<AppointmentResponse> AddLineItemAsync(
        Guid appointmentId,
        AddLineItemRequest request,
        Guid userId,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var appointment = await _appointmentRepository.GetWithLineItemsAsync(appointmentId, ct)
            ?? throw new KeyNotFoundException($"Appointment with Id '{appointmentId}' was not found.");

        if (appointment.Status is AppointmentStatus.Closed or AppointmentStatus.Cancelled)
            throw new InvalidOperationException(
                $"Cannot add line items to an appointment in '{appointment.Status}' status.");

        var oldTotal = appointment.TotalAmount.ToString("F2", CultureInfo.InvariantCulture);

        var lineItem = new AppointmentLineItem(
            appointmentId,
            request.Description,
            request.Type,
            request.UnitPrice,
            request.Quantity);

        appointment.LineItems.Add(lineItem);
        appointment.Recalculate();

        await _appointmentRepository.UpdateAsync(appointment, ct);

        await _auditLogService.LogAmountChangeAsync(
            appointmentId: appointment.Id,
            oldAmount: oldTotal,
            newAmount: appointment.TotalAmount.ToString("F2", CultureInfo.InvariantCulture),
            performedBy: userId,
            ct: ct);

        return MapToResponse(appointment);
    }

    // ── DeleteLineItemAsync ───────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task DeleteLineItemAsync(
        Guid appointmentId,
        Guid lineItemId,
        Guid userId,
        CancellationToken ct = default)
    {
        var appointment = await _appointmentRepository.GetWithLineItemsAsync(appointmentId, ct)
            ?? throw new KeyNotFoundException($"Appointment with Id '{appointmentId}' was not found.");

        if (appointment.Status is AppointmentStatus.Closed or AppointmentStatus.Cancelled)
            throw new InvalidOperationException(
                $"Cannot remove line items from an appointment in '{appointment.Status}' status.");

        var lineItem = appointment.LineItems.FirstOrDefault(li => li.Id == lineItemId)
            ?? throw new KeyNotFoundException(
                $"Line item with Id '{lineItemId}' was not found on appointment '{appointmentId}'.");

        var oldTotal = appointment.TotalAmount.ToString("F2", CultureInfo.InvariantCulture);

        appointment.LineItems.Remove(lineItem);
        appointment.Recalculate();

        await _appointmentRepository.UpdateAsync(appointment, ct);

        await _auditLogService.LogAmountChangeAsync(
            appointmentId: appointment.Id,
            oldAmount: oldTotal,
            newAmount: appointment.TotalAmount.ToString("F2", CultureInfo.InvariantCulture),
            performedBy: userId,
            ct: ct);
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
