using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Appointments;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="Appointment"/> entity.
/// </summary>
internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.ScheduledAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Store AppointmentStatus enum as an int column (see config.md rule).
        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(a => a.CancellationReason)
            .HasMaxLength(1000);

        builder.Property(a => a.Notes)
            .HasMaxLength(2000);

        builder.Property(a => a.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(a => a.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // TotalAmount is a computed C# property (sum of line items) and must NOT
        // be persisted. Ignoring it prevents EF from generating a database column.
        builder.Ignore(a => a.TotalAmount);

        // Relationship: Appointment → Pet (restrict to preserve history).
        builder.HasOne(a => a.Pet)
            .WithMany()
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relationship: Appointment → Veterinarian (User).
        builder.HasOne(a => a.Veterinarian)
            .WithMany()
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relationship: Appointment has many AppointmentLineItems.
        builder.HasMany(a => a.LineItems)
            .WithOne(li => li.Appointment)
            .HasForeignKey(li => li.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
