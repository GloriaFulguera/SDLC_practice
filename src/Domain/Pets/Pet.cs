using VeterinaryClinic.Domain.Common;
using VeterinaryClinic.Domain.Owners;

namespace VeterinaryClinic.Domain.Pets;

/// <summary>
/// Represents a pet belonging to an owner. Implements soft-delete so that
/// historical medical records and appointments are never lost when a pet is
/// removed from active listings.
/// </summary>
public sealed class Pet : EntityBase, ISoftDeletable
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    private Pet()
    {
        Name = string.Empty;
        Species = string.Empty;
        Breed = string.Empty;
    }

    /// <summary>
    /// Creates a new pet linked to an owner.
    /// </summary>
    /// <param name="name">Pet's name (indexed for search). Must not be null or whitespace.</param>
    /// <param name="species">Species (e.g. "Dog", "Cat").</param>
    /// <param name="breed">Breed or mix description.</param>
    /// <param name="dateOfBirth">Date of birth.</param>
    /// <param name="ownerId">FK to the owning <see cref="Owner"/>.</param>
    /// <param name="microchipNumber">Optional ISO microchip number (indexed).</param>
    /// <param name="tattooNumber">Optional tattoo identification number (indexed).</param>
    public Pet(
        string name,
        string species,
        string breed,
        DateOnly dateOfBirth,
        Guid ownerId,
        string? microchipNumber = null,
        string? tattooNumber = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(name));

        Name = name;
        Species = species;
        Breed = breed;
        DateOfBirth = dateOfBirth;
        OwnerId = ownerId;
        MicrochipNumber = microchipNumber;
        TattooNumber = tattooNumber;
    }

    /// <summary>Pet's common name. Indexed for search.</summary>
    public string Name { get; set; }

    public string Species { get; set; }
    public string Breed { get; set; }
    public DateOnly DateOfBirth { get; set; }

    /// <summary>ISO 11784/11785 microchip number. Nullable; indexed.</summary>
    public string? MicrochipNumber { get; set; }

    /// <summary>Tattoo identification number. Nullable; indexed.</summary>
    public string? TattooNumber { get; set; }

    // ── Relationships ─────────────────────────────────────────────────────────
    public Guid OwnerId { get; set; }
    public Owner? Owner { get; set; }

    // ── ISoftDeletable ────────────────────────────────────────────────────────
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
