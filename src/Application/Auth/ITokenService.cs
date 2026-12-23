using VeterinaryClinic.Domain.Users;

namespace VeterinaryClinic.Application.Auth;

/// <summary>
/// Generates JWT bearer tokens for authenticated users.
/// Implementations live in Infrastructure; callers depend only on this interface.
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Generates a signed JWT token for the specified user.
    /// The token contains <c>sub</c>, <c>email</c>, <c>role</c>, <c>jti</c>,
    /// <c>iat</c>, and <c>exp</c> claims.
    /// </summary>
    /// <param name="user">The authenticated user. Must not be null.</param>
    /// <returns>A signed JWT string.</returns>
    string GenerateToken(User user);
}
