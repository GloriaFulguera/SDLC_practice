using Moq;
using VeterinaryClinic.Application.Pets;
using VeterinaryClinic.Application.Pets.Dtos;
using VeterinaryClinic.Domain.Owners;
using VeterinaryClinic.Domain.Pets;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="PetService"/>.
/// All infrastructure dependencies are mocked — no database or HTTP required.
/// </summary>
[Trait("Category", "Unit")]
public class PetServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static readonly Guid DefaultOwnerId = Guid.NewGuid();

    private static Owner CreateOwner(string firstName = "Jane", string lastName = "Doe") =>
        new(firstName, lastName, "555-0100", "jane@example.com", "1 Main St");

    private static Pet CreatePet(
        string name = "Buddy",
        Guid? ownerId = null,
        Owner? owner = null)
    {
        var pet = new Pet(
            name,
            "Dog",
            "Labrador",
            new DateOnly(2020, 1, 15),
            ownerId ?? DefaultOwnerId);

        if (owner is not null)
            pet.Owner = owner;

        return pet;
    }

    private static PetService CreateSut(Mock<IPetRepository>? repo = null)
    {
        repo ??= new Mock<IPetRepository>();
        return new PetService(repo.Object);
    }

    // ── Constructor guard ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new PetService(null!));
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_WithValidRequest_ReturnsPetResponse()
    {
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.AddAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = new CreatePetRequest
        {
            Name = "Luna",
            Species = "Cat",
            Breed = "Siamese",
            DateOfBirth = new DateOnly(2021, 3, 10),
            MicrochipNumber = "123456789"
        };

        var result = await sut.CreateAsync(DefaultOwnerId, request);

        Assert.NotNull(result);
        Assert.Equal("Luna", result.Name);
        Assert.Equal("Cat", result.Species);
        Assert.Equal("Siamese", result.Breed);
        Assert.Equal(DefaultOwnerId, result.OwnerId);
        Assert.Equal("123456789", result.MicrochipNumber);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsPetViaRepository()
    {
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.AddAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = new CreatePetRequest
        {
            Name = "Max",
            DateOfBirth = new DateOnly(2019, 6, 1)
        };

        await sut.CreateAsync(DefaultOwnerId, request);

        repo.Verify(r => r.AddAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            sut.CreateAsync(DefaultOwnerId, null!));
    }

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ReturnsPetResponse()
    {
        var owner = CreateOwner("John", "Smith");
        var pet = CreatePet("Buddy", owner: owner);
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetWithOwnerAsync(pet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pet);

        var sut = CreateSut(repo);

        var result = await sut.GetByIdAsync(pet.Id);

        Assert.NotNull(result);
        Assert.Equal(pet.Id, result.Id);
        Assert.Equal("Buddy", result.Name);
        Assert.Equal("John Smith", result.OwnerName);
    }

    [Fact]
    public async Task GetByIdAsync_WithSoftDeletedOwner_ReturnsPetWithNullOwnerName()
    {
        // Pet is active; its owner has been soft-deleted so the EF query filter
        // excludes the owner from the Include → Owner navigation is null.
        var pet = CreatePet("Buddy");  // Owner nav is null (soft-deleted owner)
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetWithOwnerAsync(pet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pet);

        var sut = CreateSut(repo);

        var result = await sut.GetByIdAsync(pet.Id);

        Assert.NotNull(result);
        Assert.Equal(pet.Id, result.Id);
        Assert.Null(result.OwnerName);  // Owner is soft-deleted: name not available
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetWithOwnerAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByIdAsync_WithSoftDeletedPetId_ThrowsKeyNotFoundException()
    {
        // The EF Core global query filter excludes soft-deleted pets at the DB level;
        // the repository returns null, which the service maps to KeyNotFoundException.
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetWithOwnerAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(Guid.NewGuid()));
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_WithMultiplePets_ReturnsAllActivePets()
    {
        var pets = new List<Pet>
        {
            CreatePet("Alpha"),
            CreatePet("Beta")
        };
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetAllWithOwnerAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pets.AsReadOnly());

        var sut = CreateSut(repo);

        var result = await sut.GetAllAsync();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsEmpty_ReturnsEmptyList()
    {
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetAllWithOwnerAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Pet>().AsReadOnly());

        var sut = CreateSut(repo);

        var result = await sut.GetAllAsync();

        Assert.Empty(result);
    }

    // ── GetByOwnerIdAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetByOwnerIdAsync_WithValidOwnerId_ReturnsPetsForOwner()
    {
        var owner = CreateOwner();
        var ownerId = owner.Id;
        var pets = new List<Pet>
        {
            CreatePet("Rex", ownerId, owner),
            CreatePet("Fido", ownerId, owner)
        };
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetByOwnerIdWithOwnerAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pets.AsReadOnly());

        var sut = CreateSut(repo);

        var result = await sut.GetByOwnerIdAsync(ownerId);

        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.Equal(ownerId, r.OwnerId));
    }

    [Fact]
    public async Task GetByOwnerIdAsync_WhenNoPetsFound_ReturnsEmptyList()
    {
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetByOwnerIdWithOwnerAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Pet>().AsReadOnly());

        var sut = CreateSut(repo);

        var result = await sut.GetByOwnerIdAsync(Guid.NewGuid());

        Assert.Empty(result);
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_WithValidRequest_ReturnsUpdatedPetResponse()
    {
        var owner = CreateOwner();
        var pet = CreatePet("OldName", owner: owner);
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetWithOwnerAsync(pet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pet);
        repo.Setup(r => r.UpdateAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);
        var request = new UpdatePetRequest { Name = "NewName", Species = "Cat" };

        var result = await sut.UpdateAsync(pet.Id, request);

        Assert.Equal("NewName", result.Name);
        Assert.Equal("Cat", result.Species);
        Assert.Equal("Labrador", result.Breed);  // unchanged
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetWithOwnerAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            sut.UpdateAsync(Guid.NewGuid(), new UpdatePetRequest { Name = "New" }));
    }

    [Fact]
    public async Task UpdateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            sut.UpdateAsync(Guid.NewGuid(), null!));
    }

    // ── SoftDeleteAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task SoftDeleteAsync_WithExistingId_CallsRepositoryDeleteAsync()
    {
        var pet = CreatePet();
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetByIdAsync(pet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pet);
        repo.Setup(r => r.DeleteAsync(pet.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(repo);

        await sut.SoftDeleteAsync(pet.Id);

        repo.Verify(r => r.DeleteAsync(pet.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SoftDeleteAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);

        var sut = CreateSut(repo);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.SoftDeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task SoftDeleteAsync_WithNonExistentId_DoesNotCallDeleteBeforeConfirmingPetExists()
    {
        var missingId = Guid.NewGuid();
        var repo = new Mock<IPetRepository>();
        repo.Setup(r => r.GetByIdAsync(missingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);

        var sut = CreateSut(repo);

        try { await sut.SoftDeleteAsync(missingId); } catch { }

        repo.Verify(r => r.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
