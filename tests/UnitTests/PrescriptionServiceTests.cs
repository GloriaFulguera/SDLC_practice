using Moq;
using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Application.Prescriptions;
using VeterinaryClinic.Application.Prescriptions.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Prescriptions;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="PrescriptionService"/>.
/// All repository dependencies are mocked so no database is required.
/// </summary>
[Trait("Category", "Unit")]
public class PrescriptionServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static readonly Guid DefaultPetId = Guid.NewGuid();
    private static readonly Guid DefaultVetId = Guid.NewGuid();

    private static PrescriptionService CreateSut(
        Mock<IPrescriptionRepository>? prescriptionRepo = null,
        Mock<IAppointmentRepository>? appointmentRepo = null)
    {
        prescriptionRepo ??= new Mock<IPrescriptionRepository>();
        appointmentRepo ??= new Mock<IAppointmentRepository>();
        return new PrescriptionService(prescriptionRepo.Object, appointmentRepo.Object);
    }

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

    private static CreatePrescriptionRequest CreateValidRequest() => new()
    {
        VeterinarianId = DefaultVetId,
        Items = new[]
        {
            new CreatePrescriptionItemRequest
            {
                MedicationName = "Amoxicillin",
                Dosage = "500mg",
                Frequency = "Twice daily",
                DurationDays = 7
            }
        }
    };

    // ── Constructor guards ────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullPrescriptionRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new PrescriptionService(null!, new Mock<IAppointmentRepository>().Object));
    }

    [Fact]
    public void Constructor_NullAppointmentRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new PrescriptionService(new Mock<IPrescriptionRepository>().Object, null!));
    }

    // ── BUG-001 regression ────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_EmptyVeterinarianId_ThrowsArgumentException()
    {
        var sut = CreateSut();
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = Guid.Empty,
            Items = new[] { new CreatePrescriptionItemRequest
            {
                MedicationName = "Med",
                Dosage = "1mg",
                Frequency = "Once daily",
                DurationDays = 7
            }}
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => sut.CreateAsync(Guid.NewGuid(), request));
    }

    [Fact]
    public async Task CreateAsync_NullVeterinarianId_ThrowsArgumentException()
    {
        var sut = CreateSut();
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = null,
            Items = new[] { new CreatePrescriptionItemRequest
            {
                MedicationName = "Med",
                Dosage = "1mg",
                Frequency = "Once daily",
                DurationDays = 7
            }}
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => sut.CreateAsync(Guid.NewGuid(), request));
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => sut.CreateAsync(Guid.NewGuid(), null!));
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ReturnsPrescriptionResponse()
    {
        var prescriptionRepo = new Mock<IPrescriptionRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
        prescriptionRepo
            .Setup(r => r.AddAsync(It.IsAny<Prescription>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(prescriptionRepo, appointmentRepo);
        var result = await sut.CreateAsync(appointmentId, CreateValidRequest());

        Assert.Equal(appointmentId, result.AppointmentId);
        Assert.Equal(DefaultVetId, result.VeterinarianId);
        Assert.Single(result.Items);
        Assert.Equal("Amoxicillin", result.Items[0].MedicationName);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_PersistsPrescription()
    {
        var prescriptionRepo = new Mock<IPrescriptionRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var sut = CreateSut(prescriptionRepo, appointmentRepo);

        await sut.CreateAsync(appointmentId, CreateValidRequest());

        prescriptionRepo.Verify(
            r => r.AddAsync(It.IsAny<Prescription>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_AppointmentNotFound_ThrowsKeyNotFoundException()
    {
        var appointmentRepo = new Mock<IAppointmentRepository>();
        appointmentRepo
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        var sut = CreateSut(appointmentRepo: appointmentRepo);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.CreateAsync(Guid.NewGuid(), CreateValidRequest()));
    }

    [Fact]
    public async Task CreateAsync_ClosedAppointment_ThrowsInvalidOperationException()
    {
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var closedAppointment = CreateAppointment(AppointmentStatus.Closed);
        var appointmentId = closedAppointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(closedAppointment);

        var sut = CreateSut(appointmentRepo: appointmentRepo);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.CreateAsync(appointmentId, CreateValidRequest()));
    }

    [Fact]
    public async Task CreateAsync_ClosedAppointment_DoesNotPersist()
    {
        var prescriptionRepo = new Mock<IPrescriptionRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var closedAppointment = CreateAppointment(AppointmentStatus.Closed);
        var appointmentId = closedAppointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(closedAppointment);

        var sut = CreateSut(prescriptionRepo, appointmentRepo);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.CreateAsync(appointmentId, CreateValidRequest()));

        prescriptionRepo.Verify(
            r => r.AddAsync(It.IsAny<Prescription>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_MultipleItems_AllItemsMapped()
    {
        var prescriptionRepo = new Mock<IPrescriptionRepository>();
        var appointmentRepo = new Mock<IAppointmentRepository>();
        var appointment = CreateAppointment();
        var appointmentId = appointment.Id;

        appointmentRepo
            .Setup(r => r.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var sut = CreateSut(prescriptionRepo, appointmentRepo);
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = DefaultVetId,
            Items = new[]
            {
                new CreatePrescriptionItemRequest
                {
                    MedicationName = "Med1",
                    Dosage = "10mg",
                    Frequency = "Once daily",
                    DurationDays = 5
                },
                new CreatePrescriptionItemRequest
                {
                    MedicationName = "Med2",
                    Dosage = "20mg",
                    Frequency = "Twice daily",
                    DurationDays = 10
                }
            }
        };

        var result = await sut.CreateAsync(appointmentId, request);

        Assert.Equal(2, result.Items.Count);
    }

    // ── GetByAppointmentIdAsync ───────────────────────────────────────────────

    [Fact]
    public async Task GetByAppointmentIdAsync_ReturnsAllPrescriptions()
    {
        var prescriptionRepo = new Mock<IPrescriptionRepository>();
        var appointmentId = Guid.NewGuid();
        var prescriptions = new List<Prescription>
        {
            new Prescription(appointmentId, DefaultPetId, DefaultVetId),
            new Prescription(appointmentId, DefaultPetId, DefaultVetId)
        };

        prescriptionRepo
            .Setup(r => r.GetByAppointmentIdWithItemsAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(prescriptions.AsReadOnly());

        var sut = CreateSut(prescriptionRepo);
        var result = await sut.GetByAppointmentIdAsync(appointmentId);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetByAppointmentIdAsync_EmptyList_ReturnsEmpty()
    {
        var prescriptionRepo = new Mock<IPrescriptionRepository>();
        prescriptionRepo
            .Setup(r => r.GetByAppointmentIdWithItemsAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Prescription>().AsReadOnly());

        var sut = CreateSut(prescriptionRepo);
        var result = await sut.GetByAppointmentIdAsync(Guid.NewGuid());

        Assert.Empty(result);
    }
}
