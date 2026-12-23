using Microsoft.AspNetCore.Mvc;
using Moq;
using VeterinaryClinic.API.Controllers;
using VeterinaryClinic.Application.Prescriptions;
using VeterinaryClinic.Application.Prescriptions.Dtos;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="PrescriptionController"/>.
/// Service dependencies are mocked; no database or HTTP pipeline required.
/// </summary>
[Trait("Category", "Unit")]
public class PrescriptionControllerTests
{
    // ── Constructor guard ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullService_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new PrescriptionController(null!));
    }

    // ── GetByAppointmentId ────────────────────────────────────────────────────

    [Fact]
    public async Task GetByAppointmentId_ServiceReturnsList_ReturnsOk()
    {
        var service = new Mock<IPrescriptionService>();
        service
            .Setup(s => s.GetByAppointmentIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<PrescriptionResponse>().AsReadOnly());

        var controller = new PrescriptionController(service.Object);
        var result = await controller.GetByAppointmentId(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    // ── Create (happy path and remaining error paths) ─────────────────────────

    [Fact]
    public async Task Create_ServiceReturnsPrescription_ReturnsCreated()
    {
        var service = new Mock<IPrescriptionService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreatePrescriptionRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrescriptionResponse());

        var controller = new PrescriptionController(service.Object);
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Items = new[]
            {
                new CreatePrescriptionItemRequest
                {
                    MedicationName = "Med",
                    Dosage = "1mg",
                    Frequency = "Once daily",
                    DurationDays = 7
                }
            }
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(result);
    }

    [Fact]
    public async Task Create_ServiceThrowsKeyNotFoundException_ReturnsNotFound()
    {
        var service = new Mock<IPrescriptionService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreatePrescriptionRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Appointment not found."));

        var controller = new PrescriptionController(service.Object);
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Items = new[]
            {
                new CreatePrescriptionItemRequest
                {
                    MedicationName = "Med",
                    Dosage = "1mg",
                    Frequency = "Once daily",
                    DurationDays = 7
                }
            }
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Create_ServiceThrowsInvalidOperationException_ReturnsUnprocessableEntity()
    {
        var service = new Mock<IPrescriptionService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreatePrescriptionRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Appointment is Closed."));

        var controller = new PrescriptionController(service.Object);
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Items = new[]
            {
                new CreatePrescriptionItemRequest
                {
                    MedicationName = "Med",
                    Dosage = "1mg",
                    Frequency = "Once daily",
                    DurationDays = 7
                }
            }
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        Assert.IsType<UnprocessableEntityObjectResult>(result);
    }

    // ── BUG-001 / BUG-004 regression ─────────────────────────────────────────

    [Fact]
    public async Task Create_ServiceThrowsArgumentException_ReturnsBadRequest()
    {
        var service = new Mock<IPrescriptionService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreatePrescriptionRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("VeterinarianId must be a non-empty GUID."));

        var controller = new PrescriptionController(service.Object);
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = Guid.Empty,
            Items = new[]
            {
                new CreatePrescriptionItemRequest
                {
                    MedicationName = "Med",
                    Dosage = "1mg",
                    Frequency = "Once daily",
                    DurationDays = 7
                }
            }
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Create_ServiceThrowsArgumentException_ResponseContainsErrorMessage()
    {
        const string message = "VeterinarianId must be a non-empty GUID.";
        var service = new Mock<IPrescriptionService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreatePrescriptionRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException(message));

        var controller = new PrescriptionController(service.Object);
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = Guid.Empty,
            Items = new[]
            {
                new CreatePrescriptionItemRequest
                {
                    MedicationName = "Med",
                    Dosage = "1mg",
                    Frequency = "Once daily",
                    DurationDays = 7
                }
            }
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = badRequest.Value!.ToString()!;
        Assert.Contains(message, body);
    }
}
