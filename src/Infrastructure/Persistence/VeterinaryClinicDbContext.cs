using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Audit;
using VeterinaryClinic.Domain.Common;
using VeterinaryClinic.Domain.Inventory;
using VeterinaryClinic.Domain.MedicalRecords;
using VeterinaryClinic.Domain.Owners;
using VeterinaryClinic.Domain.Pets;
using VeterinaryClinic.Domain.Prescriptions;
using VeterinaryClinic.Domain.Users;

namespace VeterinaryClinic.Infrastructure.Persistence;

/// <summary>
/// Primary EF Core database context for the Veterinary Clinic application.
/// </summary>
/// <remarks>
/// <list type="bullet">
///   <item><see cref="SaveChangesAsync"/> automatically stamps <see cref="EntityBase.CreatedAt"/>
///   and <see cref="EntityBase.UpdatedAt"/> on insert and update respectively.</item>
///   <item>Soft-delete query filters are registered in each entity's configuration class;
///   they are applied globally so deleted <see cref="Owner"/> and <see cref="Pet"/> records
///   are excluded from all standard queries.</item>
///   <item><see cref="AuditLog"/> is append-only: attempts to update or delete an audit
///   entry through this context will throw an <see cref="InvalidOperationException"/>.</item>
/// </list>
/// </remarks>
public sealed class VeterinaryClinicDbContext : DbContext
{
    public VeterinaryClinicDbContext(DbContextOptions<VeterinaryClinicDbContext> options)
        : base(options) { }

    // ── DbSets ────────────────────────────────────────────────────────────────

    public DbSet<Owner> Owners => Set<Owner>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentLineItem> AppointmentLineItems => Set<AppointmentLineItem>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // ── Model configuration ───────────────────────────────────────────────────

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all IEntityTypeConfiguration<T> classes found in this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VeterinaryClinicDbContext).Assembly);
    }

    // ── Auto-timestamp & append-only guard ────────────────────────────────────

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTimestamps();
        GuardAuditLogImmutability();
        return await base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        StampTimestamps();
        GuardAuditLogImmutability();
        return base.SaveChanges();
    }

    /// <summary>
    /// Sets <see cref="EntityBase.CreatedAt"/> on newly added entities and
    /// <see cref="EntityBase.UpdatedAt"/> on all modified entities.
    /// </summary>
    private void StampTimestamps()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<EntityBase>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }

    /// <summary>
    /// Prevents updates and deletes of <see cref="AuditLog"/> records to enforce
    /// append-only semantics at the persistence boundary.
    /// </summary>
    private void GuardAuditLogImmutability()
    {
        var violations = ChangeTracker.Entries<AuditLog>()
            .Where(e => e.State == EntityState.Modified || e.State == EntityState.Deleted)
            .ToList();

        if (violations.Count > 0)
        {
            throw new InvalidOperationException(
                "AuditLog entries are immutable. Updates and deletes are not permitted.");
        }
    }
}
