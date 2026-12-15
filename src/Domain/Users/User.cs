using VeterinaryClinic.Domain.Common;

namespace VeterinaryClinic.Domain.Users;

/// <summary>
/// Represents a system user. Stores credentials and the role that governs
/// which endpoints the user may access.
/// </summary>
public sealed class User : EntityBase
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    // EF Core requires a parameterless constructor to materialise entities from
    // the database. The private modifier prevents accidental use in domain code.
    private User()
    {
        FirstName = string.Empty;
        LastName = string.Empty;
        Email = string.Empty;
        PasswordHash = string.Empty;
    }

    /// <summary>
    /// Creates a new active user with the specified credentials and role.
    /// </summary>
    /// <param name="firstName">Given name. Must not be null or whitespace.</param>
    /// <param name="lastName">Family name. Must not be null or whitespace.</param>
    /// <param name="email">Unique email address used for login.</param>
    /// <param name="passwordHash">Pre-computed BCrypt hash of the user's password.</param>
    /// <param name="role">Role assigned for RBAC.</param>
    public User(string firstName, string lastName, string email, string passwordHash, Role role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName, nameof(firstName));
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName, nameof(lastName));
        ArgumentException.ThrowIfNullOrWhiteSpace(email, nameof(email));
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash, nameof(passwordHash));

        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        IsActive = true;
    }

    public string FirstName { get; set; }
    public string LastName { get; set; }

    /// <summary>Unique email address. Used as the login identifier.</summary>
    public string Email { get; set; }

    /// <summary>BCrypt hash of the user's password. Never store the plain-text value.</summary>
    public string PasswordHash { get; set; }

    /// <summary>Role governing which endpoints the user may access.</summary>
    public Role Role { get; set; }

    /// <summary>False when an account has been deactivated without being deleted.</summary>
    public bool IsActive { get; set; }
}
