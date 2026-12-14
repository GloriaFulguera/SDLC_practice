using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Audit;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="AuditLog"/> entity.
/// </summary>
/// <remarks>
/// The audit log is append-only. The <see cref="VeterinaryClinicDbContext"/> enforces
/// this at the persistence boundary by throwing when it detects Modified or Deleted
/// <see cref="AuditLog"/> entries in the change tracker.
/// </remarks>
internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");

        builder.HasKey(al => al.Id);
        builder.Property(al => al.Id).ValueGeneratedNever();

        builder.Property(al => al.EntityType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.Action)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.OldValue)
            .HasMaxLength(2000);

        builder.Property(al => al.NewValue)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(al => al.Notes)
            .HasMaxLength(2000);

        // PerformedAt: defaults to now() at the database level (belt-and-suspenders
        // alongside the domain-level DateTimeOffset.UtcNow set in AuditLog.Create).
        builder.Property(al => al.PerformedAt)
            .IsRequired()
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("now()");

        builder.Property(al => al.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(al => al.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Optional FK to the related appointment (nullable).
        builder.HasOne<Domain.Appointments.Appointment>()
            .WithMany()
            .HasForeignKey(al => al.AppointmentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        // Index to allow fast filtering by appointment.
        builder.HasIndex(al => al.AppointmentId)
            .HasDatabaseName("ix_audit_logs_appointment_id");

        // Index to allow fast filtering by entity.
        builder.HasIndex(al => al.EntityId)
            .HasDatabaseName("ix_audit_logs_entity_id");
    }
}
