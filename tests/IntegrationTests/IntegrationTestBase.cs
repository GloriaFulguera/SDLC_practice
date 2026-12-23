using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Application.Auth.Dtos;
using VeterinaryClinic.Application.Owners.Dtos;
using VeterinaryClinic.Application.Pets.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Users;

namespace IntegrationTests;

/// <summary>
/// Base class for integration test classes.  Provides shared helpers for
/// registering users, obtaining JWT tokens, creating domain entities via HTTP,
/// and deserializing JSON responses consistently.
/// </summary>
public abstract class IntegrationTestBase
{
    // ── JSON options ──────────────────────────────────────────────────────────
    // JsonSerializerDefaults.Web enables case-insensitive property name matching
    // and camelCase name deserialization — mirroring ASP.NET Core's default
    // JSON serializer behaviour.
    protected static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly VeterinaryClinicWebApplicationFactory _factory;

    /// <summary>An unauthenticated HTTP client for anonymous endpoint calls.</summary>
    protected readonly HttpClient AnonymousClient;

    protected IntegrationTestBase(VeterinaryClinicWebApplicationFactory factory)
    {
        _factory = factory;
        AnonymousClient = factory.CreateClient();
    }

    // ── Authentication helpers ────────────────────────────────────────────────

    /// <summary>
    /// Registers a new user and returns the JWT token from the response.
    /// Uses a Guid suffix to guarantee a unique email per call.
    /// </summary>
    protected async Task<string> RegisterAndGetTokenAsync(
        string firstName,
        string lastName,
        string emailPrefix,
        string password,
        Role role)
    {
        var uniqueEmail = $"{emailPrefix}-{Guid.NewGuid():N}@test.com";
        var request = new RegisterRequest
        {
            FirstName = firstName,
            LastName = lastName,
            Email = uniqueEmail,
            Password = password,
            Role = role
        };

        var response = await AnonymousClient.PostAsJsonAsync("/auth/register", request, JsonOptions);
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        return auth!.Token;
    }

    /// <summary>
    /// Creates an <see cref="HttpClient"/> that sends the given JWT Bearer token with
    /// every request.
    /// </summary>
    protected HttpClient CreateAuthenticatedClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>
    /// Decodes the payload section of a JWT token and extracts the <c>sub</c> claim
    /// as a <see cref="Guid"/>. No signature validation is performed — only suitable
    /// for test code where the token was just issued by the app under test.
    /// </summary>
    protected static Guid GetUserIdFromToken(string token)
    {
        var payloadSegment = token.Split('.')[1];
        // Base64Url → Base64 padding
        var padded = payloadSegment
            .Replace('-', '+')
            .Replace('_', '/');
        padded += (padded.Length % 4) switch
        {
            2 => "==",
            3 => "=",
            _ => string.Empty
        };

        var bytes = Convert.FromBase64String(padded);
        using var doc = JsonDocument.Parse(bytes);
        var sub = doc.RootElement.GetProperty("sub").GetString()!;
        return Guid.Parse(sub);
    }

    // ── Entity creation helpers ───────────────────────────────────────────────

    /// <summary>Creates an owner via <c>POST /owners</c> and returns the response body.</summary>
    protected async Task<OwnerResponse> CreateOwnerAsync(
        HttpClient adminClient,
        string firstName = "Test",
        string lastName = "Owner",
        string? phone = null)
    {
        var request = new CreateOwnerRequest
        {
            FirstName = firstName,
            LastName = lastName,
            Phone = phone ?? $"555-{Guid.NewGuid():N}"[..12],
            Email = $"{Guid.NewGuid():N}@owner.test",
            Address = "123 Test Street"
        };

        var response = await adminClient.PostAsJsonAsync("/owners", request, JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OwnerResponse>(JsonOptions))!;
    }

    /// <summary>Creates a pet under the given owner and returns the response body.</summary>
    protected async Task<PetResponse> CreatePetAsync(
        HttpClient adminClient,
        Guid ownerId,
        string name = "TestPet")
    {
        var request = new CreatePetRequest
        {
            Name = name,
            Species = "Dog",
            Breed = "Labrador",
            DateOfBirth = new DateOnly(2020, 1, 1)
        };

        var response = await adminClient.PostAsJsonAsync(
            $"/owners/{ownerId}/pets", request, JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PetResponse>(JsonOptions))!;
    }

    /// <summary>Schedules a new appointment and returns the response body.</summary>
    protected async Task<AppointmentResponse> CreateAppointmentAsync(
        HttpClient adminClient,
        Guid petId,
        Guid veterinarianId)
    {
        var request = new CreateAppointmentRequest
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1),
            Notes = "Integration test appointment"
        };

        var response = await adminClient.PostAsJsonAsync("/appointments", request, JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions))!;
    }

    /// <summary>
    /// Posts a transition request to <c>POST /appointments/{id}/transition</c> and
    /// returns the raw <see cref="HttpResponseMessage"/> so callers can assert the
    /// status code for both success and error scenarios.
    /// </summary>
    protected Task<HttpResponseMessage> TransitionAsync(
        HttpClient client,
        Guid appointmentId,
        AppointmentStatus targetStatus,
        string? cancellationReason = null,
        decimal pendingBalance = 0m)
    {
        var request = new TransitionRequest
        {
            TargetStatus = targetStatus,
            CancellationReason = cancellationReason,
            PendingBalance = pendingBalance
        };
        return client.PostAsJsonAsync(
            $"/appointments/{appointmentId}/transition", request, JsonOptions);
    }
}
