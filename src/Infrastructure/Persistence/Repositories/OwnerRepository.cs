using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Owners;
using VeterinaryClinic.Domain.Owners;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IOwnerRepository"/>.
/// Soft-delete is handled by <see cref="RepositoryBase{T}.DeleteAsync"/>; the global
/// query filter on <see cref="Owner"/> ensures deleted owners are excluded from all
/// standard queries automatically.
/// </summary>
public sealed class OwnerRepository : RepositoryBase<Owner>, IOwnerRepository
{
    public OwnerRepository(VeterinaryClinicDbContext context) : base(context) { }

    /// <inheritdoc/>
    public async Task<Owner?> FindByPhoneAsync(string phone, CancellationToken ct = default)
        => await Context.Owners
            .FirstOrDefaultAsync(o => o.Phone == phone, ct);
}
