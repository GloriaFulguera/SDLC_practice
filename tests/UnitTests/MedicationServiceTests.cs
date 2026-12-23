using Moq;
using VeterinaryClinic.Application.Inventory;
using VeterinaryClinic.Application.Inventory.Dtos;
using VeterinaryClinic.Domain.Inventory;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="MedicationService"/>.
/// All infrastructure dependencies are mocked — no database or HTTP required.
/// </summary>
[Trait("Category", "Unit")]
public class MedicationServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Medication CreateMedication(
        string name = "Amoxicillin",
        string description = "Antibiotic",
        string unit = "mg",
        int currentStock = 100,
        decimal unitPrice = 5.00m) =>
        new(name, description, unit, currentStock, unitPrice);

    private static MedicationService CreateSut(Mock<IMedicationRepository>? repo = null)
    {
        repo ??= new Mock<IMedicationRepository>();
        return new MedicationService(repo.Object);
    }

    private static CreateMedicationRequest BuildCreateRequest(
        string name = "Amoxicillin",
        string description = "Antibiotic",
        string unit = "mg",
        int currentStock = 100,
        decimal unitPrice = 5.00m) =>
        new()
        {
            Name = name,
            Description = description,
            Unit = unit,
            CurrentStock = currentStock,
            UnitPrice = unitPrice
        };

    // ── Constructor guard ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MedicationService(null!));
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_WithValidRequest_ReturnsMedicationResponse()
    {
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.FindByNameAsync("Amoxicillin", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Medication?)null);
        repo.Setup(r => r.AddAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = BuildCreateRequest();

        var result = await sut.CreateAsync(request);

        Assert.NotNull(result);
        Assert.Equal("Amoxicillin", result.Name);
        Assert.Equal("mg", result.Unit);
        Assert.Equal(100, result.CurrentStock);
        Assert.Equal(5.00m, result.UnitPrice);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsMedicationViaRepository()
    {
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.FindByNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Medication?)null);
        repo.Setup(r => r.AddAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = BuildCreateRequest();

        await sut.CreateAsync(request);

        repo.Verify(r => r.AddAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateName_ThrowsInvalidOperationException()
    {
        var existing = CreateMedication();
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.FindByNameAsync("Amoxicillin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var sut = CreateSut(repo);
        var request = BuildCreateRequest(name: "Amoxicillin");

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateName_DoesNotPersist()
    {
        var existing = CreateMedication();
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.FindByNameAsync("Amoxicillin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var sut = CreateSut(repo);
        var request = BuildCreateRequest(name: "Amoxicillin");

        try { await sut.CreateAsync(request); } catch { }

        repo.Verify(r => r.AddAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.CreateAsync(null!));
    }

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ReturnsMedicationResponse()
    {
        var medication = CreateMedication();
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);

        var sut = CreateSut(repo);

        var result = await sut.GetByIdAsync(medication.Id);

        Assert.NotNull(result);
        Assert.Equal(medication.Id, result.Id);
        Assert.Equal("Amoxicillin", result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Medication?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(Guid.NewGuid()));
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_WithActiveMedications_ReturnsActiveOnly()
    {
        var medications = new List<Medication>
        {
            CreateMedication("Drug A"),
            CreateMedication("Drug B")
        };
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetAllActiveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(medications.AsReadOnly());

        var sut = CreateSut(repo);

        var result = await sut.GetAllAsync();

        Assert.Equal(2, result.Count);
        // Verify that GetAllActiveAsync (not GetAllAsync) was called.
        repo.Verify(r => r.GetAllActiveAsync(It.IsAny<CancellationToken>()), Times.Once);
        repo.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAllAsync_WhenNoActiveMedications_ReturnsEmptyList()
    {
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetAllActiveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Medication>().AsReadOnly());

        var sut = CreateSut(repo);

        var result = await sut.GetAllAsync();

        Assert.Empty(result);
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_WithValidRequest_ReturnsUpdatedMedicationResponse()
    {
        var medication = CreateMedication(unitPrice: 5.00m);
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);
        repo.Setup(r => r.UpdateAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = new UpdateMedicationRequest { UnitPrice = 7.50m, IsActive = false };

        var result = await sut.UpdateAsync(medication.Id, request);

        Assert.Equal(7.50m, result.UnitPrice);
        Assert.False(result.IsActive);
        Assert.Equal("mg", result.Unit);    // unchanged
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Medication?)null);

        var sut = CreateSut(repo);
        var request = new UpdateMedicationRequest { UnitPrice = 7.50m };

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(Guid.NewGuid(), request));
    }

    [Fact]
    public async Task UpdateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.UpdateAsync(Guid.NewGuid(), null!));
    }

    [Fact]
    public async Task UpdateAsync_WithConflictingNewName_ThrowsInvalidOperationException()
    {
        var medication = CreateMedication(name: "Drug A");
        var conflicting = CreateMedication(name: "Drug B");
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);
        repo.Setup(r => r.FindByNameAsync("Drug B", It.IsAny<CancellationToken>()))
            .ReturnsAsync(conflicting);

        var sut = CreateSut(repo);
        var request = new UpdateMedicationRequest { Name = "Drug B" };

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(medication.Id, request));
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_WithExistingId_CallsRepositoryDeleteAsync()
    {
        var medication = CreateMedication();
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);
        repo.Setup(r => r.DeleteAsync(medication.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);

        await sut.DeleteAsync(medication.Id);

        repo.Verify(r => r.DeleteAsync(medication.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Medication?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(Guid.NewGuid()));
    }

    // ── AdjustStockAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task AdjustStockAsync_WithPositiveAdjustment_IncreasesStock()
    {
        var medication = CreateMedication(currentStock: 50);
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);
        repo.Setup(r => r.UpdateAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);

        var result = await sut.AdjustStockAsync(medication.Id, 25);

        Assert.Equal(75, result.CurrentStock);
    }

    [Fact]
    public async Task AdjustStockAsync_WithNegativeAdjustment_DecreasesStock()
    {
        var medication = CreateMedication(currentStock: 50);
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);
        repo.Setup(r => r.UpdateAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);

        var result = await sut.AdjustStockAsync(medication.Id, -20);

        Assert.Equal(30, result.CurrentStock);
    }

    [Fact]
    public async Task AdjustStockAsync_WithAdjustmentResultingInExactlyZero_Succeeds()
    {
        var medication = CreateMedication(currentStock: 10);
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);
        repo.Setup(r => r.UpdateAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);

        var result = await sut.AdjustStockAsync(medication.Id, -10);

        Assert.Equal(0, result.CurrentStock);
    }

    [Fact]
    public async Task AdjustStockAsync_WithAdjustmentBelowZero_ThrowsInvalidOperationException()
    {
        var medication = CreateMedication(currentStock: 5);
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.AdjustStockAsync(medication.Id, -10));
    }

    [Fact]
    public async Task AdjustStockAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Medication?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            sut.AdjustStockAsync(Guid.NewGuid(), 10));
    }

    [Fact]
    public async Task AdjustStockAsync_ValidAdjustment_CallsRepositoryUpdateAsync()
    {
        var medication = CreateMedication(currentStock: 50);
        var repo = new Mock<IMedicationRepository>();
        repo.Setup(r => r.GetByIdAsync(medication.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(medication);
        repo.Setup(r => r.UpdateAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);

        await sut.AdjustStockAsync(medication.Id, 10);

        repo.Verify(r => r.UpdateAsync(It.IsAny<Medication>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
