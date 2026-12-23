using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.MedicalRecords;

namespace VeterinaryClinic.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="MedicalRecord"/> entity.
/// </summary>
internal sealed class MedicalRecordConfiguration : IEntityTypeConfiguration<MedicalRecord>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> builder)
    {
        builder.ToTable("medical_records");

        builder.HasKey(mr => mr.Id);
        builder.Property(mr => mr.Id).ValueGeneratedNever();

        builder.Property(mr => mr.Anamnesis)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(mr => mr.Diagnosis)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(mr => mr.TreatmentPlan)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(mr => mr.RecordedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(mr => mr.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(mr => mr.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Relationship: MedicalRecord → Appointment (restrict delete to preserve records).
        builder.HasOne<Domain.Appointments.Appointment>()
            .WithMany()
            .HasForeignKey(mr => mr.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relationship: MedicalRecord → Veterinarian (User).
        builder.HasOne<Domain.Users.User>()
            .WithMany()
            .HasForeignKey(mr => mr.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
