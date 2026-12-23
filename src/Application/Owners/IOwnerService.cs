using VeterinaryClinic.Application.Owners.Dtos;

namespace VeterinaryClinic.Application.Owners;

/// <summary>
/// Application service for Owner CRUD operations with soft-delete support.
/// </summary>
public interface IOwnerService
{
    /// <summary>
    /// Creates a new owner.
    /// </summary>
    /// <param name="request">Owner creation details.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created owner.</returns>
    Task<OwnerResponse> CreateAsync(CreateOwnerRequest request, CancellationToken ct = default);

    /// <summary>
    /// Returns a single active owner by Id.
    /// </summary>
    /// <param name="id">Owner identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The owner response.</returns>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no active owner exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task<OwnerResponse> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns all active (non-deleted) owners.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<OwnerResponse>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Updates an existing owner's details.
    /// </summary>
    /// <param name="id">Owner identifier.</param>
    /// <param name="request">Fields to update. Null fields are ignored.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated owner.</returns>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no active owner exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task<OwnerResponse> UpdateAsync(Guid id, UpdateOwnerRequest request, CancellationToken ct = default);

    /// <summary>
    /// Soft-deletes an owner, preserving all historical appointment and medical data.
    /// </summary>
    /// <param name="id">Owner identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no active owner exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task SoftDeleteAsync(Guid id, CancellationToken ct = default);
}
