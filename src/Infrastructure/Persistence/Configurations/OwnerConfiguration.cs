using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Owners;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="Owner"/> entity.
/// </summary>
internal sealed class OwnerConfiguration : IEntityTypeConfiguration<Owner>
{
    public void Configure(EntityTypeBuilder<Owner> builder)
    {
        builder.ToTable("owners");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.Phone)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(o => o.Email)
            .HasMaxLength(200);

        builder.Property(o => o.Address)
            .HasMaxLength(500);

        builder.Property(o => o.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(o => o.DeletedAt)
            .HasColumnType("timestamptz");

        builder.Property(o => o.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(o => o.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Index on Phone for fast look-up (see TASK.md § 4).
        builder.HasIndex(o => o.Phone)
            .HasDatabaseName("ix_owners_phone");

        // Global query filter: exclude soft-deleted records from all standard queries.
        builder.HasQueryFilter(o => !o.IsDeleted);
    }
}
