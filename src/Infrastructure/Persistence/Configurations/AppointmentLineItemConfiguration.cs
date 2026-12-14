using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Appointments;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="AppointmentLineItem"/> entity.
/// </summary>
internal sealed class AppointmentLineItemConfiguration : IEntityTypeConfiguration<AppointmentLineItem>
{
    public void Configure(EntityTypeBuilder<AppointmentLineItem> builder)
    {
        builder.ToTable("appointment_line_items");

        builder.HasKey(li => li.Id);
        builder.Property(li => li.Id).ValueGeneratedNever();

        builder.Property(li => li.Description)
            .IsRequired()
            .HasMaxLength(500);

        // Store LineItemType enum as an int column.
        builder.Property(li => li.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(li => li.UnitPrice)
            .IsRequired()
            .HasColumnType("numeric(18,4)");

        builder.Property(li => li.Quantity)
            .IsRequired();

        builder.Property(li => li.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(li => li.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Amount is a computed C# property (UnitPrice * Quantity) and must NOT
        // be persisted. Ignoring it prevents EF from generating a database column.
        builder.Ignore(li => li.Amount);
    }
}
