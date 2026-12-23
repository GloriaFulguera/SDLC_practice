using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Prescriptions;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="PrescriptionItem"/> entity.
/// </summary>
internal sealed class PrescriptionItemConfiguration : IEntityTypeConfiguration<PrescriptionItem>
{
    public void Configure(EntityTypeBuilder<PrescriptionItem> builder)
    {
        builder.ToTable("prescription_items");

        builder.HasKey(pi => pi.Id);
        builder.Property(pi => pi.Id).ValueGeneratedNever();

        builder.Property(pi => pi.MedicationName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(pi => pi.Dosage)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(pi => pi.Frequency)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(pi => pi.DurationDays)
            .IsRequired();

        builder.Property(pi => pi.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(pi => pi.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");
    }
}
