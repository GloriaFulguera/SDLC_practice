using VeterinaryClinic.Application.Common;
using VeterinaryClinic.Domain.Pets;

namespace VeterinaryClinic.Application.Pets;

/// <summary>
/// Repository for <see cref="Pet"/> persistence and pet-specific queries.
/// </summary>
public interface IPetRepository : IRepository<Pet>
{
    /// <summary>
    /// Returns all active (non-deleted) pets belonging to a given owner.
    /// </summary>
    /// <param name="ownerId">The owner's identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<Pet>> GetByOwnerIdAsync(Guid ownerId, CancellationToken ct = default);

    /// <summary>
    /// Returns a single active pet by Id with the <see cref="Pet.Owner"/> navigation
    /// property eager-loaded. Returns <c>null</c> if the pet does not exist or is
    /// soft-deleted. The <c>Owner</c> navigation will be <c>null</c> when the owner
    /// has been soft-deleted (global query filter applies to the included entity).
    /// </summary>
    Task<Pet?> GetWithOwnerAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns all active (non-deleted) pets with the <see cref="Pet.Owner"/>
    /// navigation property eager-loaded. Owner will be <c>null</c> for pets whose
    /// owner has been soft-deleted.
    /// </summary>
    Task<IReadOnlyList<Pet>> GetAllWithOwnerAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns all active (non-deleted) pets for a given owner with the
    /// <see cref="Pet.Owner"/> navigation property eager-loaded.
    /// </summary>
    Task<IReadOnlyList<Pet>> GetByOwnerIdWithOwnerAsync(Guid ownerId, CancellationToken ct = default);
}
