using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Audit;
using VeterinaryClinic.Domain.Audit;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IAuditLogRepository"/>.
/// This repository is intentionally append-only: no update or delete paths exist
/// and the DbContext's <c>GuardAuditLogImmutability</c> enforces the same constraint
/// at the persistence boundary.
/// </summary>
public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly VeterinaryClinicDbContext _context;

    public AuditLogRepository(VeterinaryClinicDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc/>
    public async Task AddAsync(AuditLog auditLog, CancellationToken ct = default)
    {
        await _context.AuditLogs.AddAsync(auditLog, ct);
        await _context.SaveChangesAsync(ct);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<AuditLog>> GetByAppointmentIdAsync(
        Guid appointmentId,
        CancellationToken ct = default)
        => await _context.AuditLogs
            .Where(a => a.AppointmentId == appointmentId)
            .OrderBy(a => a.PerformedAt)
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<AuditLog>> GetAllAsync(CancellationToken ct = default)
        => await _context.AuditLogs
            .OrderByDescending(a => a.PerformedAt)
            .ToListAsync(ct);
}
