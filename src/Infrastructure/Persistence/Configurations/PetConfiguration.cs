using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Pets;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="Pet"/> entity.
/// </summary>
internal sealed class PetConfiguration : IEntityTypeConfiguration<Pet>
{
    public void Configure(EntityTypeBuilder<Pet> builder)
    {
        builder.ToTable("pets");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.Species)
            .HasMaxLength(100);

        builder.Property(p => p.Breed)
            .HasMaxLength(100);

        // DateOnly maps to PostgreSQL 'date' column via Npgsql.
        builder.Property(p => p.DateOfBirth)
            .IsRequired();

        builder.Property(p => p.MicrochipNumber)
            .HasMaxLength(50);

        builder.Property(p => p.TattooNumber)
            .HasMaxLength(50);

        builder.Property(p => p.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(p => p.DeletedAt)
            .HasColumnType("timestamptz");

        builder.Property(p => p.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(p => p.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Indexes for fast search (see TASK.md § 4).
        builder.HasIndex(p => p.Name)
            .HasDatabaseName("ix_pets_name");

        builder.HasIndex(p => p.MicrochipNumber)
            .HasDatabaseName("ix_pets_microchip_number");

        builder.HasIndex(p => p.TattooNumber)
            .HasDatabaseName("ix_pets_tattoo_number");

        // Relationship: many Pets belong to one Owner.
        // DeleteBehavior.Restrict preserves historical appointment/medical data
        // when an Owner is soft-deleted (or even if the row were hard-deleted).
        builder.HasOne(p => p.Owner)
            .WithMany(o => o.Pets)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Global query filter: exclude soft-deleted records from all standard queries.
        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}
