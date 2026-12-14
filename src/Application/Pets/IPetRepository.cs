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
}
