using VeterinaryClinic.Application.Common;
using VeterinaryClinic.Domain.Users;

namespace VeterinaryClinic.Application.Users;

/// <summary>
/// Repository for <see cref="User"/> persistence and user-specific queries.
/// </summary>
public interface IUserRepository : IRepository<User>
{
    /// <summary>
    /// Finds a user by their email address.
    /// Returns <c>null</c> if no user with that email exists.
    /// </summary>
    /// <param name="email">The email address to search for (case-insensitive).</param>
    /// <param name="ct">Cancellation token.</param>
    Task<User?> FindByEmailAsync(string email, CancellationToken ct = default);
}
