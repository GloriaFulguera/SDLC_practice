using Microsoft.AspNetCore.Mvc;
using Moq;
using VeterinaryClinic.API.Controllers;
using VeterinaryClinic.Application.MedicalRecords;
using VeterinaryClinic.Application.MedicalRecords.Dtos;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="MedicalRecordController"/>.
/// Service dependencies are mocked; no database or HTTP pipeline required.
/// </summary>
[Trait("Category", "Unit")]
public class MedicalRecordControllerTests
{
    // ── Constructor guard ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullService_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new MedicalRecordController(null!));
    }

    // ── GetByAppointmentId ────────────────────────────────────────────────────

    [Fact]
    public async Task GetByAppointmentId_ServiceReturnsRecord_ReturnsOk()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.GetByAppointmentIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MedicalRecordResponse());

        var controller = new MedicalRecordController(service.Object);
        var result = await controller.GetByAppointmentId(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task GetByAppointmentId_ServiceThrowsKeyNotFoundException_ReturnsNotFound()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.GetByAppointmentIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("No record found."));

        var controller = new MedicalRecordController(service.Object);
        var result = await controller.GetByAppointmentId(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    // ── Create (happy path and remaining error paths) ─────────────────────────

    [Fact]
    public async Task Create_ServiceReturnsRecord_ReturnsCreated()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreateMedicalRecordRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MedicalRecordResponse());

        var controller = new MedicalRecordController(service.Object);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(result);
    }

    [Fact]
    public async Task Create_ServiceThrowsKeyNotFoundException_ReturnsNotFound()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreateMedicalRecordRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Appointment not found."));

        var controller = new MedicalRecordController(service.Object);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Create_ServiceThrowsInvalidOperationException_ReturnsUnprocessableEntity()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreateMedicalRecordRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Appointment is Closed."));

        var controller = new MedicalRecordController(service.Object);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        Assert.IsType<UnprocessableEntityObjectResult>(result);
    }

    // ── Update ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Update_ServiceReturnsRecord_ReturnsOk()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.UpdateAsync(
                It.IsAny<Guid>(),
                It.IsAny<UpdateMedicalRecordRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MedicalRecordResponse());

        var controller = new MedicalRecordController(service.Object);
        var result = await controller.Update(
            Guid.NewGuid(), new UpdateMedicalRecordRequest(), CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task Update_ServiceThrowsKeyNotFoundException_ReturnsNotFound()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.UpdateAsync(
                It.IsAny<Guid>(),
                It.IsAny<UpdateMedicalRecordRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Not found."));

        var controller = new MedicalRecordController(service.Object);
        var result = await controller.Update(
            Guid.NewGuid(), new UpdateMedicalRecordRequest(), CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Update_ServiceThrowsInvalidOperationException_ReturnsUnprocessableEntity()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.UpdateAsync(
                It.IsAny<Guid>(),
                It.IsAny<UpdateMedicalRecordRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Appointment is Closed."));

        var controller = new MedicalRecordController(service.Object);
        var result = await controller.Update(
            Guid.NewGuid(), new UpdateMedicalRecordRequest(), CancellationToken.None);

        Assert.IsType<UnprocessableEntityObjectResult>(result);
    }

    // ── GetMedicalHistory ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetMedicalHistory_ServiceReturnsList_ReturnsOk()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.GetByPetIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MedicalRecordResponse>().AsReadOnly());

        var controller = new MedicalRecordController(service.Object);
        var result = await controller.GetMedicalHistory(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    // ── BUG-001 / BUG-004 regression ─────────────────────────────────────────

    [Fact]
    public async Task Create_ServiceThrowsArgumentException_ReturnsBadRequest()
    {
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreateMedicalRecordRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("VeterinarianId must be a non-empty GUID."));

        var controller = new MedicalRecordController(service.Object);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.Empty,
            Anamnesis = "Test",
            Diagnosis = "Test",
            TreatmentPlan = "Test"
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Create_ServiceThrowsArgumentException_ResponseContainsErrorMessage()
    {
        const string message = "VeterinarianId must be a non-empty GUID.";
        var service = new Mock<IMedicalRecordService>();
        service
            .Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreateMedicalRecordRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException(message));

        var controller = new MedicalRecordController(service.Object);
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.Empty,
            Anamnesis = "Test",
            Diagnosis = "Test",
            TreatmentPlan = "Test"
        };

        var result = await controller.Create(Guid.NewGuid(), request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = badRequest.Value!.ToString()!;
        Assert.Contains(message, body);
    }
}
