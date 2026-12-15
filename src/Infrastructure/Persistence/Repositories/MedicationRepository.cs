using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Inventory;
using VeterinaryClinic.Domain.Inventory;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IMedicationRepository"/>.
/// </summary>
public sealed class MedicationRepository : RepositoryBase<Medication>, IMedicationRepository
{
    public MedicationRepository(VeterinaryClinicDbContext context) : base(context) { }

    /// <inheritdoc/>
    public async Task<Medication?> FindByNameAsync(string name, CancellationToken ct = default)
        => await Context.Medications
            .FirstOrDefaultAsync(m => m.Name == name, ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Medication>> GetAllActiveAsync(CancellationToken ct = default)
        => await Context.Medications
            .Where(m => m.IsActive)
            .OrderBy(m => m.Name)
            .ToListAsync(ct);
}
