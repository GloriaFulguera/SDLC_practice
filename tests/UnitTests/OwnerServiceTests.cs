using Moq;
using VeterinaryClinic.Application.Owners;
using VeterinaryClinic.Application.Owners.Dtos;
using VeterinaryClinic.Domain.Owners;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="OwnerService"/>.
/// All infrastructure dependencies are mocked — no database or HTTP required.
/// </summary>
[Trait("Category", "Unit")]
public class OwnerServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Owner CreateOwner(
        string firstName = "John",
        string lastName = "Doe",
        string phone = "555-0100") =>
        new(firstName, lastName, phone, "john@example.com", "123 Main St");

    private static OwnerService CreateSut(Mock<IOwnerRepository>? repo = null)
    {
        repo ??= new Mock<IOwnerRepository>();
        return new OwnerService(repo.Object);
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_WithValidRequest_ReturnsOwnerResponse()
    {
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.AddAsync(It.IsAny<Owner>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = new CreateOwnerRequest
        {
            FirstName = "Jane",
            LastName = "Smith",
            Phone = "555-0200",
            Email = "jane@example.com",
            Address = "456 Elm St"
        };

        var result = await sut.CreateAsync(request);

        Assert.NotNull(result);
        Assert.Equal("Jane", result.FirstName);
        Assert.Equal("Smith", result.LastName);
        Assert.Equal("555-0200", result.Phone);
        Assert.Equal("jane@example.com", result.Email);
        Assert.Equal("456 Elm St", result.Address);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsOwnerViaRepository()
    {
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.AddAsync(It.IsAny<Owner>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = new CreateOwnerRequest
        {
            FirstName = "Jane",
            LastName = "Smith",
            Phone = "555-0200"
        };

        await sut.CreateAsync(request);

        repo.Verify(r => r.AddAsync(It.IsAny<Owner>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.CreateAsync(null!));
    }

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ReturnsOwnerResponse()
    {
        var owner = CreateOwner();
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);

        var sut = CreateSut(repo);

        var result = await sut.GetByIdAsync(owner.Id);

        Assert.NotNull(result);
        Assert.Equal(owner.Id, result.Id);
        Assert.Equal("John", result.FirstName);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Owner?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByIdAsync_WithSoftDeletedOwner_ThrowsKeyNotFoundException()
    {
        // The EF Core global query filter excludes soft-deleted owners at the DB level;
        // the repository returns null, which the service maps to KeyNotFoundException.
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Owner?)null);  // soft-deleted → not returned by repository

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(Guid.NewGuid()));
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_WithMultipleOwners_ReturnsAllActiveOwners()
    {
        var owners = new List<Owner>
        {
            CreateOwner("Alice", "Adams", "555-0101"),
            CreateOwner("Bob", "Baker", "555-0102")
        };
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(owners.AsReadOnly());

        var sut = CreateSut(repo);

        var result = await sut.GetAllAsync();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsEmpty_ReturnsEmptyList()
    {
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Owner>().AsReadOnly());

        var sut = CreateSut(repo);

        var result = await sut.GetAllAsync();

        Assert.Empty(result);
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_WithValidRequest_ReturnsUpdatedOwnerResponse()
    {
        var owner = CreateOwner("Old", "Name", "555-0100");
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        repo.Setup(r => r.UpdateAsync(It.IsAny<Owner>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = new UpdateOwnerRequest { FirstName = "New", Phone = "555-0999" };

        var result = await sut.UpdateAsync(owner.Id, request);

        Assert.Equal("New", result.FirstName);
        Assert.Equal("Name", result.LastName);   // unchanged
        Assert.Equal("555-0999", result.Phone);
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Owner?)null);

        var sut = CreateSut(repo);
        var request = new UpdateOwnerRequest { FirstName = "New" };

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(Guid.NewGuid(), request));
    }

    [Fact]
    public async Task UpdateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.UpdateAsync(Guid.NewGuid(), null!));
    }

    // ── SoftDeleteAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task SoftDeleteAsync_WithExistingId_CallsRepositoryDeleteAsync()
    {
        var owner = CreateOwner();
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        repo.Setup(r => r.DeleteAsync(owner.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);

        await sut.SoftDeleteAsync(owner.Id);

        repo.Verify(r => r.DeleteAsync(owner.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SoftDeleteAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Owner?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.SoftDeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task SoftDeleteAsync_WithExistingId_DoesNotCallDeleteBeforeConfirmingOwnerExists()
    {
        // Verifies the guard: we first check existence, then call DeleteAsync.
        var missingId = Guid.NewGuid();
        var repo = new Mock<IOwnerRepository>();
        repo.Setup(r => r.GetByIdAsync(missingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Owner?)null);

        var sut = CreateSut(repo);

        try { await sut.SoftDeleteAsync(missingId); } catch { }

        repo.Verify(r => r.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
