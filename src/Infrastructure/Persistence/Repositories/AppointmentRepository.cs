using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Domain.Appointments;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IAppointmentRepository"/>.
/// </summary>
public sealed class AppointmentRepository : RepositoryBase<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(VeterinaryClinicDbContext context) : base(context) { }

    /// <inheritdoc/>
    /// <remarks>
    /// Eagerly loads <see cref="Appointment.LineItems"/> so that
    /// <see cref="Appointment.TotalAmount"/> can be computed without additional queries.
    /// </remarks>
    public async Task<Appointment?> GetWithLineItemsAsync(Guid id, CancellationToken ct = default)
        => await Context.Appointments
            .Include(a => a.LineItems)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Appointment>> GetByPetIdAsync(Guid petId, CancellationToken ct = default)
        => await Context.Appointments
            .Where(a => a.PetId == petId)
            .OrderByDescending(a => a.ScheduledAt)
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Appointment>> GetAllWithLineItemsAsync(CancellationToken ct = default)
        => await Context.Appointments
            .Include(a => a.LineItems)
            .OrderByDescending(a => a.ScheduledAt)
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Appointment>> GetByPetIdWithLineItemsAsync(Guid petId, CancellationToken ct = default)
        => await Context.Appointments
            .Include(a => a.LineItems)
            .Where(a => a.PetId == petId)
            .OrderByDescending(a => a.ScheduledAt)
            .ToListAsync(ct);
}
