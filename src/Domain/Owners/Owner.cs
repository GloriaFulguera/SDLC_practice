using VeterinaryClinic.Domain.Common;
using VeterinaryClinic.Domain.Pets;

namespace VeterinaryClinic.Domain.Owners;

/// <summary>
/// Represents a pet owner. Implements soft-delete so that historical
/// appointment and medical records are preserved even after a deletion request.
/// </summary>
public sealed class Owner : EntityBase, ISoftDeletable
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    private Owner()
    {
        FirstName = string.Empty;
        LastName = string.Empty;
        Phone = string.Empty;
        Email = string.Empty;
        Address = string.Empty;
    }

    /// <summary>
    /// Creates a new owner.
    /// </summary>
    /// <param name="firstName">Given name. Must not be null or whitespace.</param>
    /// <param name="lastName">Family name. Must not be null or whitespace.</param>
    /// <param name="phone">Contact phone number (indexed for lookup).</param>
    /// <param name="email">Contact email address.</param>
    /// <param name="address">Physical address.</param>
    public Owner(string firstName, string lastName, string phone, string email, string address)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName, nameof(firstName));
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName, nameof(lastName));
        ArgumentException.ThrowIfNullOrWhiteSpace(phone, nameof(phone));

        FirstName = firstName;
        LastName = lastName;
        Phone = phone;
        Email = email;
        Address = address;
    }

    public string FirstName { get; set; }
    public string LastName { get; set; }

    /// <summary>Contact phone number. Indexed for fast look-up.</summary>
    public string Phone { get; set; }

    public string Email { get; set; }
    public string Address { get; set; }

    // ── ISoftDeletable ────────────────────────────────────────────────────────
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}
