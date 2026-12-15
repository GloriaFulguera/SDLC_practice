using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using VeterinaryClinic.Application.Auth;
using VeterinaryClinic.Domain.Users;

// JwtSettings is defined in VeterinaryClinic.Application.Auth (src/Infrastructure/Auth/JwtSettings.cs
// resides in the Infrastructure directory for proximity with its consumer, but its namespace is
// Application.Auth so the Application layer can reference it without an Infrastructure dependency).
namespace VeterinaryClinic.Infrastructure.Auth;

/// <summary>
/// Generates signed JWT Bearer tokens using
/// <see cref="System.IdentityModel.Tokens.Jwt.JwtSecurityToken"/>.
/// Token claims: <c>sub</c> (UserId), <c>email</c>, <c>role</c> (Role name),
/// <c>jti</c> (unique token id), <c>iat</c>, <c>exp</c>.
/// </summary>
public sealed class JwtTokenService : ITokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(IOptions<JwtSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings.Value;
    }

    /// <inheritdoc />
    public string GenerateToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTimeOffset.UtcNow;
        var expiry = now.AddMinutes(_settings.ExpiryMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat,
                EpochTime.GetIntDate(now.UtcDateTime).ToString(),
                ClaimValueTypes.Integer64)
        };

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiry.UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
