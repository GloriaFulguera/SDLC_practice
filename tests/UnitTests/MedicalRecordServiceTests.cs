using Moq;
using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Application.MedicalRecords;
using VeterinaryClinic.Application.MedicalRecords.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.MedicalRecords;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="MedicalRecordService"/>.
/// All repository dependencies are mocked so no database is required.
/// </summary>
[Trait("Category", "Unit")]
public class MedicalRecordServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static readonly Guid DefaultPetId = Guid.NewGuid();
    private static readonly Guid DefaultVetId = Guid.NewGuid();

    private static Appointment CreateAppointment(
        AppointmentStatus status = AppointmentStatus.InProgress)
    {
        var appt = new Appointment(
            DefaultPetId,
            DefaultVetId,
            DateTimeOffset.UtcNow.AddDays(1),
            "Test appointment");

        if (status != AppointmentStatus.Scheduled)
            appt.Status = status;

        return appt;
    }

    private static MedicalRecord CreateRecord(Guid appointmentId)
        => new MedicalRecord(
            appointmentId,
            DefaultVetId,
            "Patient history",
            "Diagnosis result",
            "Treatment plan A");

    private static MedicalRecordService CreateSut(
        Mock<IMedicalRecordRepository>? medicalRecordRepo = null,
        Mock<IAppointmentRepository>? appointmentRepo = null)
    {
        medicalRecordRepo ??= new Mock<IMedicalRecordRepository>();
        appointmentRepo ??= new Mock<IAppointmentRepository>();
        return new MedicalRecordService(medicalRecordRepo.Object, appointmentRepo.Object);
    }

    // ── Constructor guard ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullMedicalRecordRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new MedicalRecordService(null!, new Mock<IAppointmentRepository>().Object));
    }

    [Fact]
    public void Constructor_NullAppointmentRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new MedicalRecordService(new Mock<IMedicalRecordRepository>().Object, null!));
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ValidRequest_ReturnsMedicalRecordResponse()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MedicalRecord?)null);
        medicalRecordRepo
            .Setup(r => r.AddAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = DefaultVetId,
            Anamnesis = "Patient history",
            Diagnosis = "Diagnosis result",
            TreatmentPlan = "Treatment plan A"
        };

        var result = await sut.CreateAsync(appointmentId, request);

        Assert.Equal(appointmentId, result.AppointmentId);
        Assert.Equal(DefaultVetId, result.VeterinarianId);
        Assert.Equal("Patient history", result.Anamnesis);
        Assert.Equal("Diagnosis result", result.Diagnosis);
        Assert.Equal("Treatment plan A", result.TreatmentPlan);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_PersistsMedicalRecord()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MedicalRecord?)null);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = DefaultVetId,
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        await sut.CreateAsync(appointmentId, request);

        medicalRecordRepo.Verify(
            r => r.AddAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ForClosedAppointment_ThrowsInvalidOperationException()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var closedAppointment = CreateAppointment(AppointmentStatus.Closed);
        var appointmentId = closedAppointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(closedAppointment);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = DefaultVetId,
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.CreateAsync(appointmentId, request));
    }

    [Fact]
    public async Task CreateAsync_ForClosedAppointment_DoesNotPersist()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var closedAppointment = CreateAppointment(AppointmentStatus.Closed);
        var appointmentId = closedAppointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(closedAppointment);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = DefaultVetId,
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.CreateAsync(appointmentId, request));

        medicalRecordRepo.Verify(
            r => r.AddAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_AppointmentNotFound_ThrowsKeyNotFoundException()
    {
        var appointmentRepo = new Mock<IAppointmentRepository>();
        appointmentRepo
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        var sut = CreateSut(appointmentRepo: appointmentRepo);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = DefaultVetId,
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.CreateAsync(Guid.NewGuid(), request));
    }

    [Fact]
    public async Task CreateAsync_RecordAlreadyExists_ThrowsInvalidOperationException()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;
        var existingRecord = CreateRecord(appointmentId);

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingRecord);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = DefaultVetId,
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.CreateAsync(appointmentId, request));
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => sut.CreateAsync(Guid.NewGuid(), null!));
    }

    // ── BUG-001 regression ────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_EmptyVeterinarianId_ThrowsArgumentException()
    {
        var sut = CreateSut();
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.Empty,
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => sut.CreateAsync(Guid.NewGuid(), request));
    }

    [Fact]
    public async Task CreateAsync_NullVeterinarianId_ThrowsArgumentException()
    {
        var sut = CreateSut();
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = null,
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => sut.CreateAsync(Guid.NewGuid(), request));
    }

    // ── GetByAppointmentIdAsync ───────────────────────────────────────────────

    [Fact]
    public async Task GetByAppointmentIdAsync_ExistingRecord_ReturnsResponse()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentId = Guid.NewGuid();
        var record = CreateRecord(appointmentId);

        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        var sut = CreateSut(medicalRecordRepo);
        var result = await sut.GetByAppointmentIdAsync(appointmentId);

        Assert.Equal(appointmentId, result.AppointmentId);
        Assert.Equal("Patient history", result.Anamnesis);
    }

    [Fact]
    public async Task GetByAppointmentIdAsync_NoRecord_ThrowsKeyNotFoundException()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MedicalRecord?)null);

        var sut = CreateSut(medicalRecordRepo);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.GetByAppointmentIdAsync(Guid.NewGuid()));
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ValidRequest_UpdatesFields()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;
        var record = CreateRecord(appointmentId);

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);
        medicalRecordRepo
            .Setup(r => r.UpdateAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new UpdateMedicalRecordRequest
        {
            Diagnosis = "Updated diagnosis"
        };

        var result = await sut.UpdateAsync(appointmentId, request);

        Assert.Equal("Updated diagnosis", result.Diagnosis);
        Assert.Equal("Patient history", result.Anamnesis); // unchanged
    }

    [Fact]
    public async Task UpdateAsync_ForClosedAppointment_ThrowsInvalidOperationException()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var closedAppointment = CreateAppointment(AppointmentStatus.Closed);
        var appointmentId = closedAppointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(closedAppointment);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.UpdateAsync(appointmentId, new UpdateMedicalRecordRequest()));
    }

    [Fact]
    public async Task UpdateAsync_AppointmentNotFound_ThrowsKeyNotFoundException()
    {
        var appointmentRepo = new Mock<IAppointmentRepository>();
        appointmentRepo
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        var sut = CreateSut(appointmentRepo: appointmentRepo);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.UpdateAsync(Guid.NewGuid(), new UpdateMedicalRecordRequest()));
    }

    [Fact]
    public async Task UpdateAsync_RecordNotFound_ThrowsKeyNotFoundException()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MedicalRecord?)null);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.UpdateAsync(appointmentId, new UpdateMedicalRecordRequest()));
    }

    [Fact]
    public async Task UpdateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => sut.UpdateAsync(Guid.NewGuid(), null!));
    }

    [Fact]
    public async Task UpdateAsync_AllFieldsNull_KeepsExistingValues()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;
        var record = CreateRecord(appointmentId);

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);
        medicalRecordRepo
            .Setup(r => r.UpdateAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new UpdateMedicalRecordRequest
        {
            Anamnesis = null,
            Diagnosis = null,
            TreatmentPlan = null
        };

        var result = await sut.UpdateAsync(appointmentId, request);

        Assert.Equal("Patient history", result.Anamnesis);
        Assert.Equal("Diagnosis result", result.Diagnosis);
        Assert.Equal("Treatment plan A", result.TreatmentPlan);
    }

    [Fact]
    public async Task UpdateAsync_WhitespaceOnlyFields_KeepsExistingValues()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;
        var record = CreateRecord(appointmentId);

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);
        medicalRecordRepo
            .Setup(r => r.UpdateAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new UpdateMedicalRecordRequest
        {
            Anamnesis = "   ",
            Diagnosis = "\t",
            TreatmentPlan = "  "
        };

        var result = await sut.UpdateAsync(appointmentId, request);

        Assert.Equal("Patient history", result.Anamnesis);
        Assert.Equal("Diagnosis result", result.Diagnosis);
        Assert.Equal("Treatment plan A", result.TreatmentPlan);
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_PersistsChanges()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;
        var record = CreateRecord(appointmentId);

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        medicalRecordRepo
            .Setup(r => r.GetByAppointmentIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);
        medicalRecordRepo
            .Setup(r => r.UpdateAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(medicalRecordRepo, appointmentRepo);
        var request = new UpdateMedicalRecordRequest { Diagnosis = "New diagnosis" };

        await sut.UpdateAsync(appointmentId, request);

        medicalRecordRepo.Verify(
            r => r.UpdateAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── GetByPetIdAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task GetByPetIdAsync_ReturnsAllRecordsForPet()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        var records = new List<MedicalRecord>
        {
            CreateRecord(Guid.NewGuid()),
            CreateRecord(Guid.NewGuid())
        };

        medicalRecordRepo
            .Setup(r => r.GetByPetIdAsync(DefaultPetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);

        var sut = CreateSut(medicalRecordRepo);
        var result = await sut.GetByPetIdAsync(DefaultPetId);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetByPetIdAsync_EmptyList_ReturnsEmpty()
    {
        var medicalRecordRepo = new Mock<IMedicalRecordRepository>();
        medicalRecordRepo
            .Setup(r => r.GetByPetIdAsync(DefaultPetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MedicalRecord>());

        var sut = CreateSut(medicalRecordRepo);
        var result = await sut.GetByPetIdAsync(DefaultPetId);

        Assert.Empty(result);
    }
}
