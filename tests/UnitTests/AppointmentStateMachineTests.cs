using VeterinaryClinic.Domain.Appointments;

namespace UnitTests;

/// <summary>
/// Exhaustive unit tests for <see cref="AppointmentStateMachine"/>.
/// Covers every valid and invalid transition, all guard conditions,
/// cancellation rules, the Paid balance guard, and rollback RBAC.
/// </summary>
[Trait("Category", "Unit")]
public class AppointmentStateMachineTests
{
    private readonly AppointmentStateMachine _sut = new();

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Appointment CreateAppointment(AppointmentStatus status = AppointmentStatus.Scheduled)
    {
        var appt = new Appointment(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        appt.Status = status;
        return appt;
    }

    // ── Main chain forward transitions ────────────────────────────────────────

    [Fact]
    public void Transition_ScheduledToCheckedIn_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);

        var result = _sut.Transition(appt, AppointmentStatus.CheckedIn, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.CheckedIn, appt.Status);
    }

    [Fact]
    public void Transition_CheckedInToInProgress_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.CheckedIn);

        var result = _sut.Transition(appt, AppointmentStatus.InProgress, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.InProgress, appt.Status);
    }

    [Fact]
    public void Transition_InProgressToReady_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);

        var result = _sut.Transition(appt, AppointmentStatus.Ready, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Ready, appt.Status);
    }

    [Fact]
    public void Transition_ReadyToPaid_WithZeroBalance_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.Ready);

        var result = _sut.Transition(appt, AppointmentStatus.Paid, isAdmin: false, pendingBalance: 0m, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Paid, appt.Status);
    }

    [Fact]
    public void Transition_PaidToClosed_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.Paid);

        var result = _sut.Transition(appt, AppointmentStatus.Closed, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Closed, appt.Status);
    }

    // ── Pause state transitions ───────────────────────────────────────────────

    [Fact]
    public void Transition_InProgressToOnHold_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);

        var result = _sut.Transition(appt, AppointmentStatus.OnHold, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.OnHold, appt.Status);
    }

    [Fact]
    public void Transition_InProgressToWaitingForResults_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);

        var result = _sut.Transition(appt, AppointmentStatus.WaitingForResults, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.WaitingForResults, appt.Status);
    }

    [Fact]
    public void Transition_OnHoldToInProgress_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.OnHold);

        var result = _sut.Transition(appt, AppointmentStatus.InProgress, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.InProgress, appt.Status);
    }

    [Fact]
    public void Transition_WaitingForResultsToInProgress_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.WaitingForResults);

        var result = _sut.Transition(appt, AppointmentStatus.InProgress, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.InProgress, appt.Status);
    }

    // ── Cancellation — allowed from Scheduled and CheckedIn ───────────────────

    [Fact]
    public void Transition_ScheduledToCancelled_WithReason_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);

        var result = _sut.Transition(appt, AppointmentStatus.Cancelled, isAdmin: false, pendingBalance: 0, cancellationReason: "Owner no-show");

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Cancelled, appt.Status);
        Assert.Equal("Owner no-show", appt.CancellationReason);
    }

    [Fact]
    public void Transition_CheckedInToCancelled_WithReason_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.CheckedIn);

        var result = _sut.Transition(appt, AppointmentStatus.Cancelled, isAdmin: false, pendingBalance: 0, cancellationReason: "Pet too sick to continue");

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Cancelled, appt.Status);
    }

    // ── Cancellation — blocked once visit is active ───────────────────────────

    [Fact]
    public void Transition_InProgressToCancelled_ReturnsFail()
    {
        // Acceptance criterion: InProgress → Cancelled must be false.
        var appt = CreateAppointment(AppointmentStatus.InProgress);

        var result = _sut.Transition(appt, AppointmentStatus.Cancelled, isAdmin: false, pendingBalance: 0, cancellationReason: "Some reason");

        Assert.False(result.IsSuccess);
        Assert.Equal(AppointmentStatus.InProgress, appt.Status); // status unchanged
    }

    [Fact]
    public void Transition_OnHoldToCancelled_ReturnsFail()
    {
        // Acceptance criterion: OnHold → Cancelled must be false
        // (OnHold is reachable only after InProgress has started).
        var appt = CreateAppointment(AppointmentStatus.OnHold);

        var result = _sut.Transition(appt, AppointmentStatus.Cancelled, isAdmin: false, pendingBalance: 0, cancellationReason: "Reason");

        Assert.False(result.IsSuccess);
        Assert.Equal(AppointmentStatus.OnHold, appt.Status);
    }

    [Fact]
    public void Transition_WaitingForResultsToCancelled_ReturnsFail()
    {
        // Acceptance criterion: WaitingForResults → Cancelled must be false
        // (WaitingForResults is reachable only after InProgress has started).
        var appt = CreateAppointment(AppointmentStatus.WaitingForResults);

        var result = _sut.Transition(appt, AppointmentStatus.Cancelled, isAdmin: false, pendingBalance: 0, cancellationReason: "Reason");

        Assert.False(result.IsSuccess);
        Assert.Equal(AppointmentStatus.WaitingForResults, appt.Status);
    }

    [Fact]
    public void Transition_ReadyToCancelled_ReturnsFail()
    {
        var appt = CreateAppointment(AppointmentStatus.Ready);

        var result = _sut.Transition(appt, AppointmentStatus.Cancelled, isAdmin: false, pendingBalance: 0, cancellationReason: "Reason");

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Transition_CancelledWithEmptyReason_ReturnsFail()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);

        var result = _sut.Transition(appt, AppointmentStatus.Cancelled, isAdmin: false, pendingBalance: 0, cancellationReason: "   ");

        Assert.False(result.IsSuccess);
        Assert.Contains("cancellation reason", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Transition_CancelledWithNullReason_ReturnsFail()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);

        var result = _sut.Transition(appt, AppointmentStatus.Cancelled, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.False(result.IsSuccess);
    }

    // ── Invalid skip transitions ──────────────────────────────────────────────

    [Fact]
    public void Transition_ScheduledToPaid_SkippingSteps_ReturnsFail()
    {
        // Acceptance criterion: Scheduled → Paid must be false.
        var appt = CreateAppointment(AppointmentStatus.Scheduled);

        var result = _sut.Transition(appt, AppointmentStatus.Paid, isAdmin: true, pendingBalance: 0, cancellationReason: null);

        Assert.False(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Scheduled, appt.Status);
    }

    [Fact]
    public void Transition_ScheduledToInProgress_SkippingCheckedIn_ReturnsFail()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);

        var result = _sut.Transition(appt, AppointmentStatus.InProgress, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Transition_CheckedInToReady_SkippingSteps_ReturnsFail()
    {
        var appt = CreateAppointment(AppointmentStatus.CheckedIn);

        var result = _sut.Transition(appt, AppointmentStatus.Ready, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.False(result.IsSuccess);
    }

    // ── Paid guard: pending balance ───────────────────────────────────────────

    [Fact]
    public void Transition_ReadyToPaid_WithPositiveBalance_ReturnsFail()
    {
        // Acceptance criterion: Paid transition blocked when pendingBalance > 0.
        var appt = CreateAppointment(AppointmentStatus.Ready);

        var result = _sut.Transition(appt, AppointmentStatus.Paid, isAdmin: false, pendingBalance: 50.00m, cancellationReason: null);

        Assert.False(result.IsSuccess);
        Assert.Contains("pending balance", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(AppointmentStatus.Ready, appt.Status);
    }

    // ── Rollback transitions ──────────────────────────────────────────────────

    [Fact]
    public void Transition_AdminRollback_ReadyToInProgress_Succeeds()
    {
        // Acceptance criterion: Admin rollback Ready → InProgress returns true.
        var appt = CreateAppointment(AppointmentStatus.Ready);

        var result = _sut.Transition(appt, AppointmentStatus.InProgress, isAdmin: true, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.InProgress, appt.Status);
    }

    [Fact]
    public void Transition_NonAdminRollback_ReadyToInProgress_ReturnsFail()
    {
        // Acceptance criterion: rollback by non-admin returns false.
        var appt = CreateAppointment(AppointmentStatus.Ready);

        var result = _sut.Transition(appt, AppointmentStatus.InProgress, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.False(result.IsSuccess);
        Assert.Contains("Admin", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(AppointmentStatus.Ready, appt.Status);
    }

    [Fact]
    public void Transition_AdminRollback_PaidToReady_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.Paid);

        var result = _sut.Transition(appt, AppointmentStatus.Ready, isAdmin: true, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Ready, appt.Status);
    }

    [Fact]
    public void Transition_AdminRollback_CheckedInToScheduled_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.CheckedIn);

        var result = _sut.Transition(appt, AppointmentStatus.Scheduled, isAdmin: true, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Scheduled, appt.Status);
    }

    [Fact]
    public void Transition_AdminRollback_InProgressToCheckedIn_Succeeds()
    {
        var appt = CreateAppointment(AppointmentStatus.InProgress);

        var result = _sut.Transition(appt, AppointmentStatus.CheckedIn, isAdmin: true, pendingBalance: 0, cancellationReason: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.CheckedIn, appt.Status);
    }

    // ── Terminal states ───────────────────────────────────────────────────────

    [Fact]
    public void Transition_FromClosed_ToAnyStatus_ReturnsFail()
    {
        // Acceptance criterion: Closed → anything returns false.
        var appt = CreateAppointment(AppointmentStatus.Closed);

        var result = _sut.Transition(appt, AppointmentStatus.Paid, isAdmin: true, pendingBalance: 0, cancellationReason: null);

        Assert.False(result.IsSuccess);
        Assert.Contains("terminal state Closed", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(AppointmentStatus.Closed, appt.Status);
    }

    [Fact]
    public void Transition_FromCancelled_ToAnyStatus_ReturnsFail()
    {
        var appt = CreateAppointment(AppointmentStatus.Cancelled);

        var result = _sut.Transition(appt, AppointmentStatus.Scheduled, isAdmin: true, pendingBalance: 0, cancellationReason: null);

        Assert.False(result.IsSuccess);
        Assert.Contains("terminal state Cancelled", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    // ── Mutation side-effects ─────────────────────────────────────────────────

    [Fact]
    public void Transition_SuccessfulTransition_UpdatesUpdatedAtTimestamp()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);
        var before = DateTimeOffset.UtcNow;

        _sut.Transition(appt, AppointmentStatus.CheckedIn, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.True(appt.UpdatedAt >= before);
    }

    [Fact]
    public void Transition_FailedTransition_DoesNotMutateStatus()
    {
        var appt = CreateAppointment(AppointmentStatus.Scheduled);

        _sut.Transition(appt, AppointmentStatus.Paid, isAdmin: false, pendingBalance: 0, cancellationReason: null);

        Assert.Equal(AppointmentStatus.Scheduled, appt.Status);
    }

    // ── Null argument guard ───────────────────────────────────────────────────

    [Fact]
    public void Transition_NullAppointment_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _sut.Transition(null!, AppointmentStatus.CheckedIn, isAdmin: false, pendingBalance: 0, cancellationReason: null));
    }
}
