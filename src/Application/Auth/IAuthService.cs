using VeterinaryClinic.Application.Auth.Dtos;

namespace VeterinaryClinic.Application.Auth;

/// <summary>
/// Application service for user registration and login.
/// Implementations must not expose infrastructure details to callers.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Registers a new user and returns a JWT for immediate use.
    /// </summary>
    /// <param name="request">Registration details. Must pass DataAnnotations validation before calling.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An <see cref="AuthResponse"/> containing the signed token and its expiry.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when a user with the same email address already exists.
    /// The caller should map this to HTTP 409.
    /// </exception>
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>
    /// Authenticates an existing user and returns a JWT.
    /// </summary>
    /// <param name="request">Login credentials.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An <see cref="AuthResponse"/> containing the signed token and its expiry.</returns>
    /// <exception cref="UnauthorizedAccessException">
    /// Thrown when the email is not found or the password does not match.
    /// The caller should map this to HTTP 401.
    /// </exception>
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}
