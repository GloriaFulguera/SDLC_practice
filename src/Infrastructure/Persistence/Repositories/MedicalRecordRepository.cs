using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.MedicalRecords;
using VeterinaryClinic.Domain.MedicalRecords;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IMedicalRecordRepository"/>.
/// </summary>
public sealed class MedicalRecordRepository : RepositoryBase<MedicalRecord>, IMedicalRecordRepository
{
    public MedicalRecordRepository(VeterinaryClinicDbContext context) : base(context) { }

    /// <inheritdoc/>
    public async Task<MedicalRecord?> GetByAppointmentIdAsync(
        Guid appointmentId,
        CancellationToken ct = default)
        => await Context.MedicalRecords
            .FirstOrDefaultAsync(mr => mr.AppointmentId == appointmentId, ct);

    /// <inheritdoc/>
    /// <remarks>
    /// This query joins through the <c>Appointments</c> table so that records for
    /// soft-deleted pets are still returned — the Pet entity is never touched by
    /// this query, so its global query filter has no effect here.
    /// </remarks>
    public async Task<IReadOnlyList<MedicalRecord>> GetByPetIdAsync(
        Guid petId,
        CancellationToken ct = default)
        => await Context.MedicalRecords
            .Where(mr => Context.Appointments
                .Any(a => a.Id == mr.AppointmentId && a.PetId == petId))
            .OrderByDescending(mr => mr.RecordedAt)
            .ToListAsync(ct);
}
