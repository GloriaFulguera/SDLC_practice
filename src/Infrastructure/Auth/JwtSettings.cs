namespace VeterinaryClinic.Infrastructure.Auth;

/// <summary>
/// Strongly-typed configuration for JWT token generation, bound from appsettings.json
/// section "Jwt". Register via <c>builder.Services.Configure&lt;JwtSettings&gt;()</c>.
/// </summary>
public sealed record JwtSettings
{
    /// <summary>Signing key. Must be at least 32 characters long.</summary>
    public required string Key { get; init; }

    /// <summary>Token issuer identifier (e.g. "VeterinaryClinicApi").</summary>
    public required string Issuer { get; init; }

    /// <summary>Intended audience for the token (e.g. "VeterinaryClinicClients").</summary>
    public required string Audience { get; init; }

    /// <summary>Token lifetime in minutes. Defaults to 60.</summary>
    public int ExpiryMinutes { get; init; } = 60;
}
