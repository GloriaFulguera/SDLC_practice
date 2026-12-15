using VeterinaryClinic.Application.Auth;

namespace VeterinaryClinic.Infrastructure.Auth;

/// <summary>
/// Password hasher backed by BCrypt.Net. Accepts an optional work factor so
/// that callers (e.g. unit tests) can lower it for performance without changing
/// production behaviour; production code uses the default value of 12.
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private readonly int _workFactor;

    /// <summary>
    /// Creates a new <see cref="BcryptPasswordHasher"/>.
    /// </summary>
    /// <param name="workFactor">
    /// BCrypt cost factor (log2 of the number of iterations).
    /// Valid range: 4–31. Defaults to 12 for production.
    /// </param>
    public BcryptPasswordHasher(int workFactor = 12)
    {
        if (workFactor is < 4 or > 31)
            throw new ArgumentOutOfRangeException(nameof(workFactor), "Work factor must be between 4 and 31.");

        _workFactor = workFactor;
    }

    /// <inheritdoc />
    public string Hash(string plainTextPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainTextPassword, nameof(plainTextPassword));
        return BCrypt.Net.BCrypt.HashPassword(plainTextPassword, _workFactor);
    }

    /// <inheritdoc />
    public bool Verify(string plainTextPassword, string hash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainTextPassword, nameof(plainTextPassword));
        ArgumentException.ThrowIfNullOrWhiteSpace(hash, nameof(hash));
        return BCrypt.Net.BCrypt.Verify(plainTextPassword, hash);
    }
}
