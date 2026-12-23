namespace VeterinaryClinic.Application.Pets.Dtos;

/// <summary>
/// Read model returned by all Pet endpoints.
/// <para>
/// <see cref="OwnerName"/> is <c>null</c> when the owning <c>Owner</c> record has been
/// soft-deleted; the pet itself is still returned to preserve historical context.
/// </para>
/// </summary>
public sealed class PetResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Species { get; init; } = string.Empty;
    public string Breed { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public string? MicrochipNumber { get; init; }
    public string? TattooNumber { get; init; }
    public Guid OwnerId { get; init; }

    /// <summary>
    /// Full name of the pet's owner. <c>null</c> if the owner has been soft-deleted.
    /// </summary>
    public string? OwnerName { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
