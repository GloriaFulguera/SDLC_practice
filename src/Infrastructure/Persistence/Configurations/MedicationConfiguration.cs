using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Inventory;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="Medication"/> entity.
/// </summary>
internal sealed class MedicationConfiguration : IEntityTypeConfiguration<Medication>
{
    public void Configure(EntityTypeBuilder<Medication> builder)
    {
        builder.ToTable("medications");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(m => m.Description)
            .HasMaxLength(1000);

        builder.Property(m => m.Unit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(m => m.CurrentStock)
            .IsRequired();

        builder.Property(m => m.UnitPrice)
            .IsRequired()
            .HasColumnType("numeric(18,4)");

        builder.Property(m => m.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(m => m.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(m => m.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Unique index on Name — medication names must be distinct in the inventory.
        builder.HasIndex(m => m.Name)
            .IsUnique()
            .HasDatabaseName("ix_medications_name");
    }
}
