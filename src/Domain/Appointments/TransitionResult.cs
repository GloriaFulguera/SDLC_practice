namespace VeterinaryClinic.Domain.Appointments;

/// <summary>
/// Represents the outcome of an appointment state transition attempt.
/// Use <see cref="Ok"/> for a successful transition and <see cref="Fail"/> for a rejected one.
/// </summary>
public sealed record TransitionResult
{
    /// <summary>Gets a value indicating whether the transition was accepted.</summary>
    public bool IsSuccess { get; init; }

    /// <summary>
    /// Human-readable explanation of why the transition was rejected.
    /// <see langword="null"/> when <see cref="IsSuccess"/> is <see langword="true"/>.
    /// </summary>
    public string? ErrorMessage { get; init; }

    // Private constructor — callers must use the factory methods below.
    private TransitionResult() { }

    /// <summary>Returns a successful transition result.</summary>
    public static TransitionResult Ok() => new() { IsSuccess = true };

    /// <summary>Returns a failed transition result with the given <paramref name="reason"/>.</summary>
    /// <param name="reason">Non-empty description of why the transition was rejected.</param>
    public static TransitionResult Fail(string reason) =>
        new() { IsSuccess = false, ErrorMessage = reason };
}
