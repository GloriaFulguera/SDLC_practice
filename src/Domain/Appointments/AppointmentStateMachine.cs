namespace VeterinaryClinic.Domain.Appointments;

/// <summary>
/// Implements the appointment lifecycle state machine with all guard rules.
/// </summary>
/// <remarks>
/// <para>
/// <b>Main chain (forward-only):</b>
/// Scheduled → CheckedIn → InProgress → Ready → Paid → Closed
/// </para>
/// <para>
/// <b>Pause states (from InProgress):</b>
/// InProgress ⇆ OnHold, InProgress ⇆ WaitingForResults
/// </para>
/// <para>
/// <b>Cancellation:</b>
/// Only from Scheduled or CheckedIn; requires a non-empty cancellation reason.
/// Blocked from InProgress, OnHold, WaitingForResults, Ready, Paid, Closed.
/// </para>
/// <para>
/// <b>Rollback (Admin only):</b>
/// Single step backward on the main chain (Paid→Ready, Ready→InProgress,
/// InProgress→CheckedIn, CheckedIn→Scheduled). Never out of Closed.
/// </para>
/// <para>
/// <b>Paid guard:</b> pendingBalance must be zero.
/// </para>
/// <para>
/// <b>Terminal states:</b> Closed and Cancelled accept no further transitions.
/// </para>
/// </remarks>
public sealed class AppointmentStateMachine : IAppointmentStateMachine
{
    // ── Allowed forward transitions ───────────────────────────────────────────

    private static readonly HashSet<(AppointmentStatus From, AppointmentStatus To)> ForwardTransitions =
        new()
        {
            // Main chain
            (AppointmentStatus.Scheduled,         AppointmentStatus.CheckedIn),
            (AppointmentStatus.CheckedIn,          AppointmentStatus.InProgress),
            (AppointmentStatus.InProgress,         AppointmentStatus.Ready),
            (AppointmentStatus.Ready,              AppointmentStatus.Paid),
            (AppointmentStatus.Paid,               AppointmentStatus.Closed),

            // Pause states
            (AppointmentStatus.InProgress,         AppointmentStatus.OnHold),
            (AppointmentStatus.InProgress,         AppointmentStatus.WaitingForResults),
            (AppointmentStatus.OnHold,             AppointmentStatus.InProgress),
            (AppointmentStatus.WaitingForResults,  AppointmentStatus.InProgress),

            // Cancellation (only from pre-InProgress states)
            (AppointmentStatus.Scheduled,          AppointmentStatus.Cancelled),
            (AppointmentStatus.CheckedIn,          AppointmentStatus.Cancelled),
        };

    // ── Allowed rollback transitions (Admin only) ─────────────────────────────

    private static readonly HashSet<(AppointmentStatus From, AppointmentStatus To)> RollbackTransitions =
        new()
        {
            (AppointmentStatus.Paid,       AppointmentStatus.Ready),
            (AppointmentStatus.Ready,      AppointmentStatus.InProgress),
            (AppointmentStatus.InProgress, AppointmentStatus.CheckedIn),
            (AppointmentStatus.CheckedIn,  AppointmentStatus.Scheduled),
        };

    // ── IAppointmentStateMachine ──────────────────────────────────────────────

    /// <inheritdoc />
    public TransitionResult Transition(
        Appointment appointment,
        AppointmentStatus targetStatus,
        bool isAdmin,
        decimal pendingBalance,
        string? cancellationReason)
    {
        ArgumentNullException.ThrowIfNull(appointment);

        var current = appointment.Status;

        // ── Terminal state guards ─────────────────────────────────────────────
        if (current is AppointmentStatus.Closed)
            return TransitionResult.Fail(
                "Appointment is in terminal state Closed; no further transitions are permitted.");

        if (current is AppointmentStatus.Cancelled)
            return TransitionResult.Fail(
                "Appointment is in terminal state Cancelled; no further transitions are permitted.");

        var key = (current, targetStatus);

        // ── Rollback path ─────────────────────────────────────────────────────
        if (RollbackTransitions.Contains(key))
        {
            if (!isAdmin)
                return TransitionResult.Fail(
                    "Only a user with the Admin role may perform a rollback transition.");

            ApplyTransition(appointment, targetStatus, cancellationReason: null);
            return TransitionResult.Ok();
        }

        // ── Forward path ──────────────────────────────────────────────────────
        if (ForwardTransitions.Contains(key))
        {
            // Guard: Paid transition requires a zero pending balance.
            if (targetStatus is AppointmentStatus.Paid && pendingBalance > 0)
                return TransitionResult.Fail(
                    $"Transition to Paid is blocked: there is a pending balance of {pendingBalance:F2}.");

            // Guard: Cancellation requires a non-empty reason.
            if (targetStatus is AppointmentStatus.Cancelled
                && string.IsNullOrWhiteSpace(cancellationReason))
                return TransitionResult.Fail(
                    "A non-empty cancellation reason is required when cancelling an appointment.");

            ApplyTransition(appointment, targetStatus, cancellationReason);
            return TransitionResult.Ok();
        }

        // ── Transition not in any allowed set ─────────────────────────────────
        return TransitionResult.Fail(
            $"Transition from {current} to {targetStatus} is not permitted.");
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static void ApplyTransition(
        Appointment appointment,
        AppointmentStatus targetStatus,
        string? cancellationReason)
    {
        appointment.Status = targetStatus;

        if (targetStatus is AppointmentStatus.Cancelled)
            appointment.CancellationReason = cancellationReason;

        appointment.UpdatedAt = DateTimeOffset.UtcNow;
    }
}
