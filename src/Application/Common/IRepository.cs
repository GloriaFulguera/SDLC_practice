namespace VeterinaryClinic.Application.Common;

/// <summary>
/// Generic CRUD repository interface. All aggregate repositories inherit from this
/// to get a consistent, minimal surface area for data access.
/// </summary>
/// <remarks>
/// <see cref="DeleteAsync"/> is semantically soft-delete for entities that implement
/// <see cref="VeterinaryClinic.Domain.Common.ISoftDeletable"/>; it is a physical delete
/// for all other entity types.
/// </remarks>
/// <typeparam name="T">The domain entity type.</typeparam>
public interface IRepository<T> where T : class
{
    /// <summary>Returns the entity with the specified identifier, or <c>null</c> if not found.</summary>
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Returns all entities of this type (global query filters still apply).</summary>
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Persists a new entity.</summary>
    Task AddAsync(T entity, CancellationToken ct = default);

    /// <summary>Persists changes to an existing entity.</summary>
    Task UpdateAsync(T entity, CancellationToken ct = default);

    /// <summary>
    /// Removes the entity identified by <paramref name="id"/>.
    /// For <see cref="VeterinaryClinic.Domain.Common.ISoftDeletable"/> entities this sets
    /// <c>IsDeleted = true</c> and records <c>DeletedAt</c> without touching the row's
    /// other columns. For non-soft-deletable entities a physical delete is performed.
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
