using Moq;
using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Application.Audit;
using VeterinaryClinic.Application.Pets;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Pets;

namespace UnitTests;

/// <summary>
/// Unit tests for the transition, rollback, and line-item methods of
/// <see cref="AppointmentService"/>. The real <see cref="AppointmentStateMachine"/>
/// is used where guard behaviour is under test; it is mocked where the focus is on
/// service wiring or audit-log calls.
/// </summary>
[Trait("Category", "Unit")]
public class AppointmentTransitionTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static readonly Guid DefaultPetId = Guid.NewGuid();
    private static readonly Guid DefaultVetId = Guid.NewGuid();
    private static readonly Guid AdminUserId  = Guid.NewGuid();

    private static Appointment CreateAppointment(
        AppointmentStatus status = AppointmentStatus.Scheduled)
    {
        var appt = new Appointment(
            DefaultPetId,
            DefaultVetId,
            DateTimeOffset.UtcNow.AddDays(1),
            "Test appointment");

        if (status != AppointmentStatus.Scheduled)
            appt.Status = status;

        return appt;
    }

    /// <summary>
    /// Creates an <see cref="AppointmentService"/> with the real state machine and
    /// the supplied (or default mock) dependencies.
    /// </summary>
    private static AppointmentService CreateSutWithRealStateMachine(
        Mock<IAppointmentRepository>? apptRepo = null,
        Mock<IAuditLogService>? auditService = null)
    {
        apptRepo    ??= new Mock<IAppointmentRepository>();
        auditService ??= new Mock<IAuditLogService>();

        auditService
            .Setup(s => s.LogStatusChangeAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        auditService
            .Setup(s => s.LogAmountChangeAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new AppointmentService(
            apptRepo.Object,
            new Mock<IPetRepository>().Object,
            new AppointmentStateMachine(),
            auditService.Object);
    }

    /// <summary>
    /// Creates an <see cref="AppointmentService"/> with a mocked state machine for
    /// tests that focus on service wiring rather than transition guards.
    /// </summary>
    private static AppointmentService CreateSutWithMockedStateMachine(
        Mock<IAppointmentRepository> apptRepo,
        Mock<IAppointmentStateMachine> stateMachine,
        Mock<IAuditLogService>? auditService = null)
    {
        auditService ??= new Mock<IAuditLogService>();

        auditService
            .Setup(s => s.LogStatusChangeAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        auditService
            .Setup(s => s.LogAmountChangeAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new AppointmentService(
            apptRepo.Object,
            new Mock<IPetRepository>().Object,
            stateMachine.Object,
            auditService.Object);
    }

    // ── TransitionAsync — guard-level (real state machine) ────────────────────

    [Fact]
    public async Task TransitionAsync_ValidScheduledToCheckedIn_ReturnsUpdatedAppointment()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new TransitionRequest { TargetStatus = AppointmentStatus.CheckedIn };

        var result = await sut.TransitionAsync(appt.Id, request, AdminUserId, isAdmin: false);

        Assert.NotNull(result);
        Assert.Equal("CheckedIn", result.Status);
    }

    [Fact]
    public async Task TransitionAsync_InvalidSkipTransition_ThrowsInvalidOperationException()
    {
        // Scheduled → Paid is not a permitted forward transition.
        var appt = CreateAppointment(AppointmentStatus.Scheduled);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new TransitionRequest { TargetStatus = AppointmentStatus.Paid };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.TransitionAsync(appt.Id, request, AdminUserId, isAdmin: false));
    }

    [Fact]
    public async Task TransitionAsync_PaidTransitionWithPositiveBalance_ThrowsInvalidOperationException()
    {
        var appt = CreateAppointment(AppointmentStatus.Ready);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new TransitionRequest
        {
            TargetStatus   = AppointmentStatus.Paid,
            PendingBalance = 100m   // non-zero → Paid guard fires
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.TransitionAsync(appt.Id, request, AdminUserId, isAdmin: false));
    }

    [Fact]
    public async Task TransitionAsync_PaidTransitionWithZeroBalance_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.Ready);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new TransitionRequest
        {
            TargetStatus   = AppointmentStatus.Paid,
            PendingBalance = 0m
        };

        var result = await sut.TransitionAsync(appt.Id, request, AdminUserId, isAdmin: false);

        Assert.Equal("Paid", result.Status);
    }

    [Fact]
    public async Task TransitionAsync_CancellationFromInProgress_ThrowsInvalidOperationException()
    {
        // InProgress → Cancelled is blocked by the state machine.
        var appt = CreateAppointment(AppointmentStatus.InProgress);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new TransitionRequest
        {
            TargetStatus       = AppointmentStatus.Cancelled,
            CancellationReason = "Changed mind"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.TransitionAsync(appt.Id, request, AdminUserId, isAdmin: false));
    }

    [Fact]
    public async Task TransitionAsync_AppointmentNotFound_ThrowsKeyNotFoundException()
    {
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new TransitionRequest { TargetStatus = AppointmentStatus.CheckedIn };

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.TransitionAsync(Guid.NewGuid(), request, AdminUserId, isAdmin: false));
    }

    [Fact]
    public async Task TransitionAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSutWithRealStateMachine();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => sut.TransitionAsync(Guid.NewGuid(), null!, AdminUserId, isAdmin: false));
    }

    // ── TransitionAsync — service wiring (mocked state machine) ──────────────

    [Fact]
    public async Task TransitionAsync_ValidTransition_CallsRepositoryUpdateOnce()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var stateMachine = new Mock<IAppointmentStateMachine>();
        stateMachine
            .Setup(sm => sm.Transition(
                It.IsAny<Appointment>(),
                It.IsAny<AppointmentStatus>(),
                It.IsAny<bool>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>()))
            .Returns(TransitionResult.Ok());

        var sut = CreateSutWithMockedStateMachine(apptRepo, stateMachine);
        var request = new TransitionRequest { TargetStatus = AppointmentStatus.CheckedIn };

        await sut.TransitionAsync(appt.Id, request, AdminUserId, isAdmin: false);

        apptRepo.Verify(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TransitionAsync_ValidTransition_CallsAuditLogServiceOnce()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var stateMachine = new Mock<IAppointmentStateMachine>();
        stateMachine
            .Setup(sm => sm.Transition(
                It.IsAny<Appointment>(),
                It.IsAny<AppointmentStatus>(),
                It.IsAny<bool>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>()))
            .Returns(TransitionResult.Ok());

        var auditService = new Mock<IAuditLogService>();
        auditService
            .Setup(s => s.LogStatusChangeAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithMockedStateMachine(apptRepo, stateMachine, auditService);
        var request = new TransitionRequest { TargetStatus = AppointmentStatus.CheckedIn };

        await sut.TransitionAsync(appt.Id, request, AdminUserId, isAdmin: false);

        auditService.Verify(
            s => s.LogStatusChangeAsync(
                appt.Id, It.IsAny<string>(), It.IsAny<string>(),
                AdminUserId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TransitionAsync_FailedTransition_DoesNotCallRepositoryUpdate()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var stateMachine = new Mock<IAppointmentStateMachine>();
        stateMachine
            .Setup(sm => sm.Transition(
                It.IsAny<Appointment>(),
                It.IsAny<AppointmentStatus>(),
                It.IsAny<bool>(),
                It.IsAny<decimal>(),
                It.IsAny<string?>()))
            .Returns(TransitionResult.Fail("Not permitted."));

        var sut = CreateSutWithMockedStateMachine(apptRepo, stateMachine);
        var request = new TransitionRequest { TargetStatus = AppointmentStatus.Paid };

        try { await sut.TransitionAsync(appt.Id, request, AdminUserId, isAdmin: false); }
        catch { /* expected */ }

        apptRepo.Verify(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── RollbackAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task RollbackAsync_AsAdmin_UpdatesStatusOneStepBack()
    {
        var appt = CreateAppointment(AppointmentStatus.Ready);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithRealStateMachine(apptRepo);

        var result = await sut.RollbackAsync(appt.Id, AdminUserId, isAdmin: true);

        // Ready → InProgress
        Assert.Equal("InProgress", result.Status);
    }

    [Fact]
    public async Task RollbackAsync_AsNonAdmin_ThrowsUnauthorizedAccessException()
    {
        var sut = CreateSutWithRealStateMachine();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => sut.RollbackAsync(Guid.NewGuid(), Guid.NewGuid(), isAdmin: false));
    }

    [Fact]
    public async Task RollbackAsync_FromScheduled_ThrowsInvalidOperationException()
    {
        // Scheduled has no rollback target (it is the first step in the main chain).
        var appt = CreateAppointment(AppointmentStatus.Scheduled);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSutWithRealStateMachine(apptRepo);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.RollbackAsync(appt.Id, AdminUserId, isAdmin: true));
    }

    [Fact]
    public async Task RollbackAsync_AppointmentNotFound_ThrowsKeyNotFoundException()
    {
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        var sut = CreateSutWithRealStateMachine(apptRepo);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.RollbackAsync(Guid.NewGuid(), AdminUserId, isAdmin: true));
    }

    [Fact]
    public async Task RollbackAsync_ValidRollback_CallsAuditLogServiceOnce()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var auditService = new Mock<IAuditLogService>();
        auditService
            .Setup(s => s.LogStatusChangeAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithRealStateMachine(apptRepo, auditService);

        await sut.RollbackAsync(appt.Id, AdminUserId, isAdmin: true);

        auditService.Verify(
            s => s.LogStatusChangeAsync(
                appt.Id, "InProgress", "CheckedIn",
                AdminUserId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── AddLineItemAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task AddLineItemAsync_ValidRequest_AddsLineItemAndUpdatesTotal()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new AddLineItemRequest
        {
            Description = "Consultation",
            Type        = LineItemType.Service,
            UnitPrice   = 50m,
            Quantity    = 1
        };

        var result = await sut.AddLineItemAsync(appt.Id, request, AdminUserId);

        Assert.Single(result.LineItems);
        Assert.Equal(50m, result.TotalAmount);
        Assert.Equal("Consultation", result.LineItems[0].Description);
    }

    [Fact]
    public async Task AddLineItemAsync_ValidRequest_CallsAuditLogServiceOnce()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var auditService = new Mock<IAuditLogService>();
        auditService
            .Setup(s => s.LogAmountChangeAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithRealStateMachine(apptRepo, auditService);
        var request = new AddLineItemRequest
        {
            Description = "Vaccine",
            Type        = LineItemType.Medication,
            UnitPrice   = 25m,
            Quantity    = 2
        };

        await sut.AddLineItemAsync(appt.Id, request, AdminUserId);

        auditService.Verify(
            s => s.LogAmountChangeAsync(
                appt.Id, "0.00", "50.00",
                AdminUserId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AddLineItemAsync_AppointmentNotFound_ThrowsKeyNotFoundException()
    {
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new AddLineItemRequest
        {
            Description = "Consultation",
            Type        = LineItemType.Service,
            UnitPrice   = 50m,
            Quantity    = 1
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.AddLineItemAsync(Guid.NewGuid(), request, AdminUserId));
    }

    [Fact]
    public async Task AddLineItemAsync_ClosedAppointment_ThrowsInvalidOperationException()
    {
        var appt = CreateAppointment(AppointmentStatus.Closed);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new AddLineItemRequest
        {
            Description = "Consultation",
            Type        = LineItemType.Service,
            UnitPrice   = 50m,
            Quantity    = 1
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.AddLineItemAsync(appt.Id, request, AdminUserId));
    }

    [Fact]
    public async Task AddLineItemAsync_CancelledAppointment_ThrowsInvalidOperationException()
    {
        var appt = CreateAppointment(AppointmentStatus.Cancelled);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSutWithRealStateMachine(apptRepo);
        var request = new AddLineItemRequest
        {
            Description = "Consultation",
            Type        = LineItemType.Service,
            UnitPrice   = 50m,
            Quantity    = 1
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.AddLineItemAsync(appt.Id, request, AdminUserId));
    }

    [Fact]
    public async Task AddLineItemAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSutWithRealStateMachine();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => sut.AddLineItemAsync(Guid.NewGuid(), null!, AdminUserId));
    }

    // ── DeleteLineItemAsync ───────────────────────────────────────────────────

    [Fact]
    public async Task DeleteLineItemAsync_ValidRequest_RemovesLineItemAndUpdatesTotal()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);
        var lineItem = new AppointmentLineItem(appt.Id, "X-Ray", LineItemType.Service, 80m, 1);
        appt.LineItems.Add(lineItem);

        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithRealStateMachine(apptRepo);

        // Before removal total = 80
        await sut.DeleteLineItemAsync(appt.Id, lineItem.Id, AdminUserId);

        // After removal: collection should be empty; TotalAmount = 0
        Assert.Empty(appt.LineItems);
        Assert.Equal(0m, appt.TotalAmount);
    }

    [Fact]
    public async Task DeleteLineItemAsync_ValidRequest_CallsAuditLogServiceOnce()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);
        var lineItem = new AppointmentLineItem(appt.Id, "Blood Test", LineItemType.Service, 40m, 1);
        appt.LineItems.Add(lineItem);

        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);
        apptRepo.Setup(r => r.UpdateAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var auditService = new Mock<IAuditLogService>();
        auditService
            .Setup(s => s.LogAmountChangeAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSutWithRealStateMachine(apptRepo, auditService);

        await sut.DeleteLineItemAsync(appt.Id, lineItem.Id, AdminUserId);

        auditService.Verify(
            s => s.LogAmountChangeAsync(
                appt.Id, "40.00", "0.00",
                AdminUserId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteLineItemAsync_AppointmentNotFound_ThrowsKeyNotFoundException()
    {
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        var sut = CreateSutWithRealStateMachine(apptRepo);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.DeleteLineItemAsync(Guid.NewGuid(), Guid.NewGuid(), AdminUserId));
    }

    [Fact]
    public async Task DeleteLineItemAsync_LineItemNotFound_ThrowsKeyNotFoundException()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSutWithRealStateMachine(apptRepo);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.DeleteLineItemAsync(appt.Id, Guid.NewGuid(), AdminUserId));
    }

    [Fact]
    public async Task DeleteLineItemAsync_ClosedAppointment_ThrowsInvalidOperationException()
    {
        var appt = CreateAppointment(AppointmentStatus.Closed);
        var lineItem = new AppointmentLineItem(appt.Id, "Consultation", LineItemType.Service, 50m, 1);
        appt.LineItems.Add(lineItem);

        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSutWithRealStateMachine(apptRepo);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.DeleteLineItemAsync(appt.Id, lineItem.Id, AdminUserId));
    }
}
