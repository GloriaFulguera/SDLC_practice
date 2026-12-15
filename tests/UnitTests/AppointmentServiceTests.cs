using Moq;
using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Application.Audit;
using VeterinaryClinic.Application.Pets;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Pets;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="AppointmentService"/>.
/// All infrastructure dependencies are mocked — no database or HTTP required.
/// </summary>
[Trait("Category", "Unit")]
public class AppointmentServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static readonly Guid DefaultPetId = Guid.NewGuid();
    private static readonly Guid DefaultVetId = Guid.NewGuid();

    private static Pet CreatePet(Guid? id = null)
    {
        var pet = new Pet(
            "Buddy",
            "Dog",
            "Labrador",
            new DateOnly(2020, 1, 15),
            Guid.NewGuid());

        // Override Id via reflection is not needed; we use mock setup by any Guid.
        return pet;
    }

    private static Appointment CreateAppointment(
        Guid? petId = null,
        Guid? vetId = null,
        AppointmentStatus status = AppointmentStatus.Scheduled)
    {
        var appt = new Appointment(
            petId ?? DefaultPetId,
            vetId ?? DefaultVetId,
            DateTimeOffset.UtcNow.AddDays(1),
            "Test appointment");

        if (status != AppointmentStatus.Scheduled)
            appt.Status = status;

        return appt;
    }

    private static AppointmentService CreateSut(
        Mock<IAppointmentRepository>? apptRepo = null,
        Mock<IPetRepository>? petRepo = null,
        Mock<IAppointmentStateMachine>? stateMachine = null,
        Mock<IAuditLogService>? auditLogService = null)
    {
        apptRepo ??= new Mock<IAppointmentRepository>();
        petRepo ??= new Mock<IPetRepository>();
        stateMachine ??= new Mock<IAppointmentStateMachine>();
        auditLogService ??= new Mock<IAuditLogService>();
        return new AppointmentService(
            apptRepo.Object,
            petRepo.Object,
            stateMachine.Object,
            auditLogService.Object);
    }

    // ── Constructor guards ────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullAppointmentRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => new AppointmentService(
                null!,
                new Mock<IPetRepository>().Object,
                new Mock<IAppointmentStateMachine>().Object,
                new Mock<IAuditLogService>().Object));
    }

    [Fact]
    public void Constructor_NullPetRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => new AppointmentService(
                new Mock<IAppointmentRepository>().Object,
                null!,
                new Mock<IAppointmentStateMachine>().Object,
                new Mock<IAuditLogService>().Object));
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_WithValidRequest_ReturnsScheduledAppointmentResponse()
    {
        var pet = CreatePet();
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pet);

        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.AddAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(apptRepo, petRepo);
        var request = new CreateAppointmentRequest
        {
            PetId = DefaultPetId,
            VeterinarianId = DefaultVetId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1),
            Notes = "First visit"
        };

        var result = await sut.CreateAsync(request);

        Assert.NotNull(result);
        Assert.Equal(DefaultPetId, result.PetId);
        Assert.Equal(DefaultVetId, result.VeterinarianId);
        Assert.Equal("Scheduled", result.Status);
        Assert.Empty(result.LineItems);
        Assert.Equal(0m, result.TotalAmount);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsAppointmentViaRepository()
    {
        var pet = CreatePet();
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pet);

        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.AddAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(apptRepo, petRepo);
        var request = new CreateAppointmentRequest
        {
            PetId = DefaultPetId,
            VeterinarianId = DefaultVetId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1)
        };

        await sut.CreateAsync(request);

        apptRepo.Verify(r => r.AddAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithSoftDeletedOrMissingPet_ThrowsInvalidOperationException()
    {
        // The EF Core global query filter returns null for soft-deleted pets;
        // the service must throw InvalidOperationException so the controller maps to 422.
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);

        var sut = CreateSut(petRepo: petRepo);
        var request = new CreateAppointmentRequest
        {
            PetId = Guid.NewGuid(),
            VeterinarianId = DefaultVetId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1)
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_WithSoftDeletedOrMissingPet_DoesNotPersistAppointment()
    {
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);

        var apptRepo = new Mock<IAppointmentRepository>();
        var sut = CreateSut(apptRepo, petRepo);

        var request = new CreateAppointmentRequest
        {
            PetId = Guid.NewGuid(),
            VeterinarianId = DefaultVetId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1)
        };

        try { await sut.CreateAsync(request); } catch { }

        apptRepo.Verify(r => r.AddAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.CreateAsync(null!));
    }

    [Fact]
    public async Task CreateAsync_DefaultsStatusToScheduled()
    {
        var pet = CreatePet();
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pet);

        Appointment? capturedAppointment = null;
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.AddAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
            .Callback<Appointment, CancellationToken>((a, _) => capturedAppointment = a)
            .Returns(Task.CompletedTask);

        var sut = CreateSut(apptRepo, petRepo);
        await sut.CreateAsync(new CreateAppointmentRequest
        {
            PetId = DefaultPetId,
            VeterinarianId = DefaultVetId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1)
        });

        Assert.NotNull(capturedAppointment);
        Assert.Equal(AppointmentStatus.Scheduled, capturedAppointment!.Status);
    }

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ReturnsAppointmentWithLineItems()
    {
        var appt = CreateAppointment();
        appt.LineItems.Add(new AppointmentLineItem(appt.Id, "Consultation", LineItemType.Service, 50m, 1));

        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSut(apptRepo);

        var result = await sut.GetByIdAsync(appt.Id);

        Assert.NotNull(result);
        Assert.Equal(appt.Id, result.Id);
        Assert.Single(result.LineItems);
        Assert.Equal(50m, result.TotalAmount);
        Assert.Equal("Service", result.LineItems[0].Type);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        var sut = CreateSut(apptRepo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsLineItemsArray_EvenWhenEmpty()
    {
        var appt = CreateAppointment();  // no line items added
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSut(apptRepo);

        var result = await sut.GetByIdAsync(appt.Id);

        Assert.NotNull(result.LineItems);
        Assert.Empty(result.LineItems);
        Assert.Equal(0m, result.TotalAmount);
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_WithMultipleAppointments_ReturnsAll()
    {
        var appointments = new List<Appointment>
        {
            CreateAppointment(),
            CreateAppointment()
        };
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetAllWithLineItemsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointments.AsReadOnly());

        var sut = CreateSut(apptRepo);

        var result = await sut.GetAllAsync();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsEmpty_ReturnsEmptyList()
    {
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetAllWithLineItemsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Appointment>().AsReadOnly());

        var sut = CreateSut(apptRepo);

        var result = await sut.GetAllAsync();

        Assert.Empty(result);
    }

    // ── GetByPetIdAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task GetByPetIdAsync_WithValidPetId_ReturnsAppointmentsForPet()
    {
        var petId = Guid.NewGuid();
        var appointments = new List<Appointment>
        {
            CreateAppointment(petId: petId),
            CreateAppointment(petId: petId)
        };
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetByPetIdWithLineItemsAsync(petId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointments.AsReadOnly());

        var sut = CreateSut(apptRepo);

        var result = await sut.GetByPetIdAsync(petId);

        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.Equal(petId, r.PetId));
    }

    [Fact]
    public async Task GetByPetIdAsync_WhenNoneFound_ReturnsEmptyList()
    {
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetByPetIdWithLineItemsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Appointment>().AsReadOnly());

        var sut = CreateSut(apptRepo);

        var result = await sut.GetByPetIdAsync(Guid.NewGuid());

        Assert.Empty(result);
    }

    // ── Status mapping ────────────────────────────────────────────────────────

    [Theory]
    [InlineData(AppointmentStatus.Scheduled, "Scheduled")]
    [InlineData(AppointmentStatus.CheckedIn, "CheckedIn")]
    [InlineData(AppointmentStatus.InProgress, "InProgress")]
    [InlineData(AppointmentStatus.Ready, "Ready")]
    [InlineData(AppointmentStatus.Paid, "Paid")]
    [InlineData(AppointmentStatus.Closed, "Closed")]
    [InlineData(AppointmentStatus.Cancelled, "Cancelled")]
    public async Task GetByIdAsync_MapsStatusToEnumName(AppointmentStatus status, string expectedName)
    {
        var appt = CreateAppointment(status: status);
        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSut(apptRepo);

        var result = await sut.GetByIdAsync(appt.Id);

        Assert.Equal(expectedName, result.Status);
    }

    // ── TotalAmount ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WithMultipleLineItems_ReturnsSummedTotalAmount()
    {
        var appt = CreateAppointment();
        appt.LineItems.Add(new AppointmentLineItem(appt.Id, "Consultation", LineItemType.Service, 50m, 1));
        appt.LineItems.Add(new AppointmentLineItem(appt.Id, "Vaccine", LineItemType.Medication, 30m, 2));

        var apptRepo = new Mock<IAppointmentRepository>();
        apptRepo.Setup(r => r.GetWithLineItemsAsync(appt.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        var sut = CreateSut(apptRepo);

        var result = await sut.GetByIdAsync(appt.Id);

        // 50*1 + 30*2 = 110
        Assert.Equal(110m, result.TotalAmount);
        Assert.Equal(2, result.LineItems.Count);
    }
}
