using Microsoft.Extensions.Options;
using Moq;
using VeterinaryClinic.Application.Auth;
using VeterinaryClinic.Application.Auth.Dtos;
using VeterinaryClinic.Application.Users;
using VeterinaryClinic.Domain.Users;
using VeterinaryClinic.Infrastructure.Auth;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="AuthService"/>.
/// All infrastructure dependencies are mocked — no database or HTTP required.
/// </summary>
[Trait("Category", "Unit")]
public class AuthServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static JwtSettings DefaultJwtSettings => new()
    {
        Key = "unit-test-secret-key-must-be-at-least-32-chars!!",
        Issuer = "TestIssuer",
        Audience = "TestAudience",
        ExpiryMinutes = 60
    };

    private static IOptions<JwtSettings> CreateOptions() =>
        Options.Create(DefaultJwtSettings);

    private static User CreateActiveUser(string email = "user@example.com") =>
        new("John", "Doe", email, "hashedpassword", Role.Veterinarian);

    private static AuthService CreateSut(
        Mock<IUserRepository>? userRepo = null,
        Mock<IPasswordHasher>? hasher = null,
        Mock<ITokenService>? tokenService = null,
        IOptions<JwtSettings>? options = null)
    {
        userRepo ??= new Mock<IUserRepository>();
        hasher ??= new Mock<IPasswordHasher>();
        tokenService ??= new Mock<ITokenService>();
        options ??= CreateOptions();
        return new AuthService(userRepo.Object, hasher.Object, tokenService.Object, options);
    }

    // ── RegisterAsync — success path ─────────────────────────────────────────

    [Fact]
    public async Task RegisterAsync_WithNewEmail_ReturnsAuthResponse()
    {
        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync("new@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);
        userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hash("secret123")).Returns("bcrypt-hash");

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(t => t.GenerateToken(It.IsAny<User>())).Returns("jwt-token");

        var sut = CreateSut(userRepo, hasher, tokenService);
        var request = new RegisterRequest
        {
            FirstName = "Jane",
            LastName = "Smith",
            Email = "new@example.com",
            Password = "secret123",
            Role = Role.PetOwner
        };

        var response = await sut.RegisterAsync(request);

        Assert.NotNull(response);
        Assert.Equal("jwt-token", response.Token);
        Assert.True(response.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task RegisterAsync_WithNewEmail_CallsHashPasswordExactlyOnce()
    {
        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);
        userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(t => t.GenerateToken(It.IsAny<User>())).Returns("token");

        var sut = CreateSut(userRepo, hasher, tokenService);
        var request = new RegisterRequest
        {
            FirstName = "Jane", LastName = "Smith",
            Email = "new@example.com", Password = "pass1234",
            Role = Role.Veterinarian
        };

        await sut.RegisterAsync(request);

        hasher.Verify(h => h.Hash("pass1234"), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WithNewEmail_PersistsUserViaRepository()
    {
        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);
        userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(t => t.GenerateToken(It.IsAny<User>())).Returns("token");

        var sut = CreateSut(userRepo, hasher, tokenService);
        var request = new RegisterRequest
        {
            FirstName = "Jane", LastName = "Smith",
            Email = "new@example.com", Password = "pass1234",
            Role = Role.Admin
        };

        await sut.RegisterAsync(request);

        userRepo.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── RegisterAsync — duplicate email ──────────────────────────────────────

    [Fact]
    public async Task RegisterAsync_WithDuplicateEmail_ThrowsInvalidOperationException()
    {
        var existingUser = CreateActiveUser("taken@example.com");

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync("taken@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingUser);

        var sut = CreateSut(userRepo);
        var request = new RegisterRequest
        {
            FirstName = "New", LastName = "User",
            Email = "taken@example.com", Password = "pass1234",
            Role = Role.PetOwner
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_WithDuplicateEmail_DoesNotAddUserToRepository()
    {
        var existingUser = CreateActiveUser("taken@example.com");

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync("taken@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingUser);

        var sut = CreateSut(userRepo);
        var request = new RegisterRequest
        {
            FirstName = "New", LastName = "User",
            Email = "taken@example.com", Password = "pass1234",
            Role = Role.PetOwner
        };

        try { await sut.RegisterAsync(request); } catch { }

        userRepo.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── LoginAsync — success path ─────────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_WithCorrectCredentials_ReturnsTokenResponse()
    {
        var user = CreateActiveUser("user@example.com");

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync("user@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify("correct-password", user.PasswordHash)).Returns(true);

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(t => t.GenerateToken(user)).Returns("valid-jwt");

        var sut = CreateSut(userRepo, hasher, tokenService);
        var request = new LoginRequest { Email = "user@example.com", Password = "correct-password" };

        var response = await sut.LoginAsync(request);

        Assert.NotNull(response);
        Assert.Equal("valid-jwt", response.Token);
        Assert.True(response.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task LoginAsync_WithCorrectCredentials_TokenExpiresInConfiguredMinutes()
    {
        var user = CreateActiveUser();

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(true);

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(t => t.GenerateToken(It.IsAny<User>())).Returns("token");

        var settings = DefaultJwtSettings with { ExpiryMinutes = 30 };
        var sut = CreateSut(userRepo, hasher, tokenService, Options.Create(settings));

        var before = DateTimeOffset.UtcNow;
        var response = await sut.LoginAsync(new LoginRequest { Email = user.Email, Password = "pw" });
        var after = DateTimeOffset.UtcNow;

        Assert.True(response.ExpiresAt >= before.AddMinutes(30).AddSeconds(-2));
        Assert.True(response.ExpiresAt <= after.AddMinutes(30).AddSeconds(2));
    }

    // ── LoginAsync — wrong password ───────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsUnauthorizedAccessException()
    {
        var user = CreateActiveUser("user@example.com");

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync("user@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify("wrong-password", user.PasswordHash)).Returns(false);

        var sut = CreateSut(userRepo, hasher);
        var request = new LoginRequest { Email = "user@example.com", Password = "wrong-password" };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.LoginAsync(request));
    }

    // ── LoginAsync — user not found ────────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_WithNonExistentEmail_ThrowsUnauthorizedAccessException()
    {
        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync("unknown@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

        var sut = CreateSut(userRepo);
        var request = new LoginRequest { Email = "unknown@example.com", Password = "any-password" };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.LoginAsync(request));
    }

    // ── LoginAsync — inactive user ─────────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ThrowsUnauthorizedAccessException()
    {
        var user = CreateActiveUser("user@example.com");
        user.IsActive = false;

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.FindByEmailAsync("user@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(true);

        var sut = CreateSut(userRepo, hasher);
        var request = new LoginRequest { Email = "user@example.com", Password = "any-password" };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.LoginAsync(request));
    }

    // ── Guard clauses ──────────────────────────────────────────────────────────

    [Fact]
    public async Task RegisterAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.RegisterAsync(null!));
    }

    [Fact]
    public async Task LoginAsync_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();
        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.LoginAsync(null!));
    }
}
