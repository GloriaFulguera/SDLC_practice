using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Prescriptions;
using VeterinaryClinic.Domain.Prescriptions;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IPrescriptionRepository"/>.
/// </summary>
public sealed class PrescriptionRepository : RepositoryBase<Prescription>, IPrescriptionRepository
{
    public PrescriptionRepository(VeterinaryClinicDbContext context) : base(context) { }

    /// <inheritdoc/>
    public async Task<Prescription?> GetByIdWithItemsAsync(Guid id, CancellationToken ct = default)
        => await Context.Prescriptions
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Prescription>> GetByAppointmentIdWithItemsAsync(
        Guid appointmentId,
        CancellationToken ct = default)
        => await Context.Prescriptions
            .Include(p => p.Items)
            .Where(p => p.AppointmentId == appointmentId)
            .OrderByDescending(p => p.IssuedAt)
            .ToListAsync(ct);
}
