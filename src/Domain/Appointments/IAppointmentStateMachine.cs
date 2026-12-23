namespace VeterinaryClinic.Domain.Appointments;

/// <summary>
/// Centralized authority for all appointment state transitions.
/// Controllers and services must delegate every status change through this interface
/// and must never branch on <see cref="AppointmentStatus"/> values directly.
/// </summary>
public interface IAppointmentStateMachine
{
    /// <summary>
    /// Attempts to move <paramref name="appointment"/> to <paramref name="targetStatus"/>.
    /// </summary>
    /// <remarks>
    /// When the transition is accepted the method mutates <paramref name="appointment"/>
    /// (sets <see cref="Appointment.Status"/>, <see cref="Appointment.CancellationReason"/> if
    /// applicable, and <c>UpdatedAt</c>). The caller is responsible for persisting the change.
    /// </remarks>
    /// <param name="appointment">The appointment to transition. Must not be <see langword="null"/>.</param>
    /// <param name="targetStatus">The desired target status.</param>
    /// <param name="isAdmin">
    ///   <see langword="true"/> when the acting user holds the Admin role.
    ///   Required for rollback transitions.
    /// </param>
    /// <param name="pendingBalance">
    ///   Outstanding unpaid amount. Must be zero for the
    ///   <see cref="AppointmentStatus.Paid"/> transition to succeed.
    /// </param>
    /// <param name="cancellationReason">
    ///   Required (non-empty) when <paramref name="targetStatus"/> is
    ///   <see cref="AppointmentStatus.Cancelled"/>; ignored otherwise.
    /// </param>
    /// <returns>
    ///   A <see cref="TransitionResult"/> with <c>IsSuccess = true</c> if the transition was
    ///   accepted, or <c>IsSuccess = false</c> plus a descriptive <c>ErrorMessage</c> otherwise.
    /// </returns>
    TransitionResult Transition(
        Appointment appointment,
        AppointmentStatus targetStatus,
        bool isAdmin,
        decimal pendingBalance,
        string? cancellationReason);
}
