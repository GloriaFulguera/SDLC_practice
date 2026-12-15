using VeterinaryClinic.Application.Pets.Dtos;

namespace VeterinaryClinic.Application.Pets;

/// <summary>
/// Application service for Pet CRUD operations with soft-delete support.
/// </summary>
public interface IPetService
{
    /// <summary>
    /// Creates a new pet linked to the specified owner.
    /// </summary>
    /// <param name="ownerId">The owner's identifier (from route).</param>
    /// <param name="request">Pet creation details.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created pet.</returns>
    Task<PetResponse> CreateAsync(Guid ownerId, CreatePetRequest request, CancellationToken ct = default);

    /// <summary>
    /// Returns a single active pet by Id with owner information.
    /// </summary>
    /// <param name="id">Pet identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The pet response.</returns>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no active pet exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task<PetResponse> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns all active (non-deleted) pets.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<PetResponse>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns all active pets belonging to the specified owner.
    /// </summary>
    /// <param name="ownerId">The owner's identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<PetResponse>> GetByOwnerIdAsync(Guid ownerId, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing pet's details.
    /// </summary>
    /// <param name="id">Pet identifier.</param>
    /// <param name="request">Fields to update. Null fields are ignored.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated pet.</returns>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no active pet exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task<PetResponse> UpdateAsync(Guid id, UpdatePetRequest request, CancellationToken ct = default);

    /// <summary>
    /// Soft-deletes a pet, preserving all historical appointment and medical data.
    /// </summary>
    /// <param name="id">Pet identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no active pet exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task SoftDeleteAsync(Guid id, CancellationToken ct = default);
}
