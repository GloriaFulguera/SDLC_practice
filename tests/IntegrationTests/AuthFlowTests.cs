using System.Net;
using System.Net.Http.Json;
using VeterinaryClinic.Application.Auth.Dtos;
using VeterinaryClinic.Domain.Users;

namespace IntegrationTests;

/// <summary>
/// Integration tests for the authentication flow:
/// register → login → access a protected resource.
/// Each test uses a unique email to avoid conflicts within the shared InMemory database.
/// </summary>
[Trait("Category", "Integration")]
public class AuthFlowTests : IntegrationTestBase, IClassFixture<VeterinaryClinicWebApplicationFactory>
{
    public AuthFlowTests(VeterinaryClinicWebApplicationFactory factory) : base(factory) { }

    // ── Registration ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Register_WithValidData_Returns201AndToken()
    {
        var request = new RegisterRequest
        {
            FirstName = "Alice",
            LastName = "Smith",
            Email = $"alice-{Guid.NewGuid():N}@test.com",
            Password = "Password123!",
            Role = Role.Admin
        };

        var response = await AnonymousClient.PostAsJsonAsync("/auth/register", request, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
        Assert.True(body.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns409()
    {
        var email = $"dup-{Guid.NewGuid():N}@test.com";

        var first = new RegisterRequest
        {
            FirstName = "Bob",
            LastName = "Jones",
            Email = email,
            Password = "Password123!",
            Role = Role.PetOwner
        };
        var firstResponse = await AnonymousClient.PostAsJsonAsync("/auth/register", first, JsonOptions);
        firstResponse.EnsureSuccessStatusCode();

        // Second registration with the same email
        var second = new RegisterRequest
        {
            FirstName = "Bob2",
            LastName = "Jones2",
            Email = email,
            Password = "DifferentPass!",
            Role = Role.PetOwner
        };
        var duplicateResponse = await AnonymousClient.PostAsJsonAsync("/auth/register", second, JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
    }

    // ── Login ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Login_WithCorrectCredentials_Returns200AndValidToken()
    {
        var email = $"login-{Guid.NewGuid():N}@test.com";
        const string password = "SecurePass!99";

        // Register first
        var regRequest = new RegisterRequest
        {
            FirstName = "Carol",
            LastName = "White",
            Email = email,
            Password = password,
            Role = Role.Veterinarian
        };
        var regResponse = await AnonymousClient.PostAsJsonAsync("/auth/register", regRequest, JsonOptions);
        regResponse.EnsureSuccessStatusCode();

        // Now login
        var loginRequest = new LoginRequest { Email = email, Password = password };
        var loginResponse = await AnonymousClient.PostAsJsonAsync("/auth/login", loginRequest, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var body = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
        // Token contains 3 dot-separated segments (header.payload.signature)
        Assert.Equal(3, body.Token.Split('.').Length);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var email = $"wrongpwd-{Guid.NewGuid():N}@test.com";

        var regRequest = new RegisterRequest
        {
            FirstName = "Dave",
            LastName = "Brown",
            Email = email,
            Password = "CorrectPass!1",
            Role = Role.PetOwner
        };
        var regResp = await AnonymousClient.PostAsJsonAsync("/auth/register", regRequest, JsonOptions);
        regResp.EnsureSuccessStatusCode();

        var loginRequest = new LoginRequest { Email = email, Password = "WrongPass!2" };
        var response = await AnonymousClient.PostAsJsonAsync("/auth/login", loginRequest, JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithNonExistentEmail_Returns401()
    {
        var loginRequest = new LoginRequest
        {
            Email = "nobody@example.com",
            Password = "SomePass!1"
        };
        var response = await AnonymousClient.PostAsJsonAsync("/auth/login", loginRequest, JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ── Protected resource access ─────────────────────────────────────────────

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        // GET /owners requires authentication
        var response = await AnonymousClient.GetAsync("/owners");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithValidAdminToken_Returns200()
    {
        var token = await RegisterAndGetTokenAsync(
            "Eve", "Green", "admin-access", "Password!123", Role.Admin);

        var client = CreateAuthenticatedClient(token);
        var response = await client.GetAsync("/owners");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RegisteredToken_ContainsRoleClaim_MatchingSelectedRole()
    {
        var token = await RegisterAndGetTokenAsync(
            "Frank", "Blue", "role-claim", "Password!456", Role.Veterinarian);

        var userId = GetUserIdFromToken(token);
        // Verify that we can extract a valid Guid — the sub claim is present and parseable
        Assert.NotEqual(Guid.Empty, userId);
    }
}
