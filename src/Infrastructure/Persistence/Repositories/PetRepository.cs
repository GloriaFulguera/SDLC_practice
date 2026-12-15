using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Pets;
using VeterinaryClinic.Domain.Pets;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IPetRepository"/>.
/// Soft-delete is handled by <see cref="RepositoryBase{T}.DeleteAsync"/>; the global
/// query filter on <see cref="Pet"/> ensures deleted pets are excluded from all
/// standard queries automatically.
/// </summary>
public sealed class PetRepository : RepositoryBase<Pet>, IPetRepository
{
    public PetRepository(VeterinaryClinicDbContext context) : base(context) { }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Pet>> GetByOwnerIdAsync(Guid ownerId, CancellationToken ct = default)
        => await Context.Pets
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<Pet?> GetWithOwnerAsync(Guid id, CancellationToken ct = default)
        => await Context.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Pet>> GetAllWithOwnerAsync(CancellationToken ct = default)
        => await Context.Pets
            .Include(p => p.Owner)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Pet>> GetByOwnerIdWithOwnerAsync(Guid ownerId, CancellationToken ct = default)
        => await Context.Pets
            .Include(p => p.Owner)
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
}
