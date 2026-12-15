using VeterinaryClinic.Application.Pets.Dtos;
using VeterinaryClinic.Domain.Pets;

namespace VeterinaryClinic.Application.Pets;

/// <summary>
/// Handles Pet CRUD operations with soft-delete semantics.
/// Deleted pets are excluded from all active queries via the EF Core global query
/// filter registered in <c>PetConfiguration</c>.
/// </summary>
public sealed class PetService : IPetService
{
    private readonly IPetRepository _petRepository;

    public PetService(IPetRepository petRepository)
    {
        ArgumentNullException.ThrowIfNull(petRepository);
        _petRepository = petRepository;
    }

    /// <inheritdoc />
    public async Task<PetResponse> CreateAsync(Guid ownerId, CreatePetRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var pet = new Pet(
            request.Name,
            request.Species,
            request.Breed,
            request.DateOfBirth,
            ownerId,
            request.MicrochipNumber,
            request.TattooNumber);

        await _petRepository.AddAsync(pet, ct);

        return MapToResponse(pet);
    }

    /// <inheritdoc />
    public async Task<PetResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var pet = await _petRepository.GetWithOwnerAsync(id, ct);

        if (pet is null)
            throw new KeyNotFoundException($"Pet with Id '{id}' was not found.");

        return MapToResponse(pet);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PetResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var pets = await _petRepository.GetAllWithOwnerAsync(ct);
        return pets.Select(MapToResponse).ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PetResponse>> GetByOwnerIdAsync(Guid ownerId, CancellationToken ct = default)
    {
        var pets = await _petRepository.GetByOwnerIdWithOwnerAsync(ownerId, ct);
        return pets.Select(MapToResponse).ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<PetResponse> UpdateAsync(Guid id, UpdatePetRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var pet = await _petRepository.GetWithOwnerAsync(id, ct);

        if (pet is null)
            throw new KeyNotFoundException($"Pet with Id '{id}' was not found.");

        // Only apply non-null, non-whitespace values to allow partial updates.
        if (!string.IsNullOrWhiteSpace(request.Name))
            pet.Name = request.Name;

        if (!string.IsNullOrWhiteSpace(request.Species))
            pet.Species = request.Species;

        if (!string.IsNullOrWhiteSpace(request.Breed))
            pet.Breed = request.Breed;

        if (request.DateOfBirth.HasValue)
            pet.DateOfBirth = request.DateOfBirth.Value;

        // Allow explicit null to clear optional identifiers.
        if (request.MicrochipNumber is not null)
            pet.MicrochipNumber = string.IsNullOrWhiteSpace(request.MicrochipNumber)
                ? null
                : request.MicrochipNumber;

        if (request.TattooNumber is not null)
            pet.TattooNumber = string.IsNullOrWhiteSpace(request.TattooNumber)
                ? null
                : request.TattooNumber;

        await _petRepository.UpdateAsync(pet, ct);

        return MapToResponse(pet);
    }

    /// <inheritdoc />
    public async Task SoftDeleteAsync(Guid id, CancellationToken ct = default)
    {
        var pet = await _petRepository.GetByIdAsync(id, ct);

        if (pet is null)
            throw new KeyNotFoundException($"Pet with Id '{id}' was not found.");

        // RepositoryBase.DeleteAsync detects ISoftDeletable and sets IsDeleted + DeletedAt
        // instead of issuing a physical DELETE statement.
        await _petRepository.DeleteAsync(id, ct);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static PetResponse MapToResponse(Pet pet) => new()
    {
        Id = pet.Id,
        Name = pet.Name,
        Species = pet.Species,
        Breed = pet.Breed,
        DateOfBirth = pet.DateOfBirth,
        MicrochipNumber = pet.MicrochipNumber,
        TattooNumber = pet.TattooNumber,
        OwnerId = pet.OwnerId,
        OwnerName = pet.Owner is not null
            ? $"{pet.Owner.FirstName} {pet.Owner.LastName}".Trim()
            : null,
        CreatedAt = pet.CreatedAt,
        UpdatedAt = pet.UpdatedAt
    };
}
