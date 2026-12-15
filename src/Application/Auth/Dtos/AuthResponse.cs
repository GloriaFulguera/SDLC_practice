namespace VeterinaryClinic.Application.Auth.Dtos;

/// <summary>
/// Response payload returned by both <c>POST /auth/register</c> and <c>POST /auth/login</c>.
/// </summary>
public sealed class AuthResponse
{
    /// <summary>Signed JWT Bearer token the client must include in subsequent requests.</summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>UTC timestamp at which the token expires.</summary>
    public DateTimeOffset ExpiresAt { get; init; }
}
