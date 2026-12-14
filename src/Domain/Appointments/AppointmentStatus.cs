namespace VeterinaryClinic.Domain.Appointments;

/// <summary>
/// All valid states an appointment can occupy in its lifecycle.
/// </summary>
/// <remarks>
/// Mapping to TASK.md § 3 names:
///   <see cref="Scheduled"/>        → "Appointment"
///   <see cref="CheckedIn"/>        → "CheckIn"
///   All other values map directly (same names in the spec).
/// </remarks>
public enum AppointmentStatus
{
    /// <summary>
    /// Appointment has been scheduled but the pet has not yet arrived.
    /// Corresponds to "Appointment" in TASK.md § 3.
    /// </summary>
    Scheduled = 1,

    /// <summary>
    /// Pet has arrived and been checked in at reception.
    /// Corresponds to "CheckIn" in TASK.md § 3.
    /// </summary>
    CheckedIn = 2,

    /// <summary>Veterinarian is actively attending the pet.</summary>
    InProgress = 3,

    /// <summary>Appointment is temporarily paused (e.g., owner unavailable).</summary>
    OnHold = 4,

    /// <summary>Waiting for lab or diagnostic results before proceeding.</summary>
    WaitingForResults = 5,

    /// <summary>Visit is complete; awaiting payment.</summary>
    Ready = 6,

    /// <summary>Payment has been received in full.</summary>
    Paid = 7,

    /// <summary>Terminal state. No further transitions are allowed.</summary>
    Closed = 8,

    /// <summary>
    /// Appointment was cancelled before the visit began.
    /// Only reachable from <see cref="Scheduled"/> or <see cref="CheckedIn"/>;
    /// a non-empty cancellation reason is required.
    /// </summary>
    Cancelled = 9,
}
