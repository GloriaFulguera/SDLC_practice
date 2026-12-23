using VeterinaryClinic.Application.Owners.Dtos;
using VeterinaryClinic.Domain.Owners;

namespace VeterinaryClinic.Application.Owners;

/// <summary>
/// Handles Owner CRUD operations with soft-delete semantics.
/// Deleted owners are excluded from all active queries via the EF Core global query
/// filter registered in <c>OwnerConfiguration</c>.
/// </summary>
public sealed class OwnerService : IOwnerService
{
    private readonly IOwnerRepository _ownerRepository;

    public OwnerService(IOwnerRepository ownerRepository)
    {
        ArgumentNullException.ThrowIfNull(ownerRepository);
        _ownerRepository = ownerRepository;
    }

    /// <inheritdoc />
    public async Task<OwnerResponse> CreateAsync(CreateOwnerRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var owner = new Owner(
            request.FirstName,
            request.LastName,
            request.Phone,
            request.Email,
            request.Address);

        await _ownerRepository.AddAsync(owner, ct);

        return MapToResponse(owner);
    }

    /// <inheritdoc />
    public async Task<OwnerResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var owner = await _ownerRepository.GetByIdAsync(id, ct);

        if (owner is null)
            throw new KeyNotFoundException($"Owner with Id '{id}' was not found.");

        return MapToResponse(owner);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OwnerResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var owners = await _ownerRepository.GetAllAsync(ct);
        return owners.Select(MapToResponse).ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<OwnerResponse> UpdateAsync(Guid id, UpdateOwnerRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var owner = await _ownerRepository.GetByIdAsync(id, ct);

        if (owner is null)
            throw new KeyNotFoundException($"Owner with Id '{id}' was not found.");

        // Only apply non-null, non-whitespace values to allow partial updates.
        if (!string.IsNullOrWhiteSpace(request.FirstName))
            owner.FirstName = request.FirstName;

        if (!string.IsNullOrWhiteSpace(request.LastName))
            owner.LastName = request.LastName;

        if (!string.IsNullOrWhiteSpace(request.Phone))
            owner.Phone = request.Phone;

        if (request.Email is not null)
            owner.Email = request.Email;

        if (request.Address is not null)
            owner.Address = request.Address;

        await _ownerRepository.UpdateAsync(owner, ct);

        return MapToResponse(owner);
    }

    /// <inheritdoc />
    public async Task SoftDeleteAsync(Guid id, CancellationToken ct = default)
    {
        var owner = await _ownerRepository.GetByIdAsync(id, ct);

        if (owner is null)
            throw new KeyNotFoundException($"Owner with Id '{id}' was not found.");

        // RepositoryBase.DeleteAsync detects ISoftDeletable and sets IsDeleted + DeletedAt
        // instead of issuing a physical DELETE statement.
        await _ownerRepository.DeleteAsync(id, ct);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static OwnerResponse MapToResponse(Owner owner) => new()
    {
        Id = owner.Id,
        FirstName = owner.FirstName,
        LastName = owner.LastName,
        Phone = owner.Phone,
        Email = owner.Email,
        Address = owner.Address,
        CreatedAt = owner.CreatedAt,
        UpdatedAt = owner.UpdatedAt
    };
}
