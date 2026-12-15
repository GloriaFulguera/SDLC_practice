using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Prescriptions;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="Prescription"/> entity.
/// </summary>
internal sealed class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("prescriptions");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Notes)
            .HasMaxLength(2000);

        builder.Property(p => p.IssuedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(p => p.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(p => p.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Relationship: Prescription → Appointment.
        builder.HasOne<Domain.Appointments.Appointment>()
            .WithMany()
            .HasForeignKey(p => p.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relationship: Prescription → Pet.
        builder.HasOne<Domain.Pets.Pet>()
            .WithMany()
            .HasForeignKey(p => p.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relationship: Prescription → Veterinarian (User).
        builder.HasOne<Domain.Users.User>()
            .WithMany()
            .HasForeignKey(p => p.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relationship: Prescription has many PrescriptionItems.
        builder.HasMany(p => p.Items)
            .WithOne(pi => pi.Prescription)
            .HasForeignKey(pi => pi.PrescriptionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
