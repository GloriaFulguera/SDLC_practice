using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Common;
using VeterinaryClinic.Domain.Common;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// Base EF Core repository implementation providing default CRUD behaviour.
/// Concrete repositories inherit this class and may override any method or add
/// aggregate-specific query methods.
/// </summary>
/// <typeparam name="T">Domain entity type derived from <see cref="EntityBase"/>.</typeparam>
public abstract class RepositoryBase<T> : IRepository<T> where T : EntityBase
{
    /// <summary>The shared DbContext instance for this unit of work scope.</summary>
    protected readonly VeterinaryClinicDbContext Context;

    protected RepositoryBase(VeterinaryClinicDbContext context)
    {
        Context = context;
    }

    /// <inheritdoc/>
    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await Context.Set<T>().FirstOrDefaultAsync(e => e.Id == id, ct);

    /// <inheritdoc/>
    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
        => await Context.Set<T>().ToListAsync(ct);

    /// <inheritdoc/>
    public virtual async Task AddAsync(T entity, CancellationToken ct = default)
    {
        await Context.Set<T>().AddAsync(entity, ct);
        await Context.SaveChangesAsync(ct);
    }

    /// <inheritdoc/>
    public virtual async Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        Context.Set<T>().Update(entity);
        await Context.SaveChangesAsync(ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// For <see cref="ISoftDeletable"/> entities (Owner, Pet) the row is NOT physically
    /// removed: instead <c>IsDeleted</c> is set to <c>true</c> and <c>DeletedAt</c>
    /// is recorded. The global query filter in each entity's EF configuration will
    /// then exclude the row from all standard queries. For all other entity types a
    /// physical delete is performed.
    /// </remarks>
    public virtual async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await GetByIdAsync(id, ct);
        if (entity is null)
            return;

        if (entity is ISoftDeletable softDeletable)
        {
            softDeletable.IsDeleted = true;
            softDeletable.DeletedAt = DateTimeOffset.UtcNow;
            Context.Set<T>().Update(entity);
        }
        else
        {
            Context.Set<T>().Remove(entity);
        }

        await Context.SaveChangesAsync(ct);
    }
}
