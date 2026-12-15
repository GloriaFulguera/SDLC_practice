namespace VeterinaryClinic.Application.Auth;

/// <summary>
/// Abstracts one-way password hashing so the application layer does not depend
/// on a specific hashing library. Implementations live in Infrastructure.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Produces a one-way hash of the given plain-text password suitable for
    /// safe storage in the database.
    /// </summary>
    /// <param name="plainTextPassword">The raw password. Must not be null or whitespace.</param>
    /// <returns>A hash string that can be stored safely.</returns>
    string Hash(string plainTextPassword);

    /// <summary>
    /// Verifies that a plain-text password matches a previously computed hash.
    /// </summary>
    /// <param name="plainTextPassword">The password supplied by the user.</param>
    /// <param name="hash">The stored hash to compare against.</param>
    /// <returns><c>true</c> if the password matches; otherwise <c>false</c>.</returns>
    bool Verify(string plainTextPassword, string hash);
}
