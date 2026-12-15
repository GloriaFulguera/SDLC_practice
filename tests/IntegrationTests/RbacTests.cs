using System.Net;
using System.Net.Http.Json;
using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Users;

namespace IntegrationTests;

/// <summary>
/// Integration tests that verify Role-Based Access Control (RBAC).
/// Every role-restricted endpoint must return HTTP 403 Forbidden when called
/// by a user who does not hold the required role.
/// </summary>
[Trait("Category", "Integration")]
public class RbacTests : IntegrationTestBase, IClassFixture<VeterinaryClinicWebApplicationFactory>
{
    public RbacTests(VeterinaryClinicWebApplicationFactory factory) : base(factory) { }

    // ── Shared setup helpers ──────────────────────────────────────────────────

    private async Task<HttpClient> GetAdminClientAsync() =>
        CreateAuthenticatedClient(await RegisterAndGetTokenAsync(
            "Admin", "Rbac", "rbac-admin", "AdminPass!1", Role.Admin));

    private async Task<HttpClient> GetVetClientAsync() =>
        CreateAuthenticatedClient(await RegisterAndGetTokenAsync(
            "Vet", "Rbac", "rbac-vet", "VetPass!1", Role.Veterinarian));

    private async Task<HttpClient> GetPetOwnerClientAsync() =>
        CreateAuthenticatedClient(await RegisterAndGetTokenAsync(
            "PO", "Rbac", "rbac-po", "POPass!1", Role.PetOwner));

    // ── Audit log endpoint (Admin only) ───────────────────────────────────────

    [Fact]
    public async Task GetAuditLogs_AsAdmin_Returns200()
    {
        var adminClient = await GetAdminClientAsync();
        var response = await adminClient.GetAsync("/audit-logs");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogs_AsVeterinarian_Returns403()
    {
        var vetClient = await GetVetClientAsync();
        var response = await vetClient.GetAsync("/audit-logs");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogs_AsPetOwner_Returns403()
    {
        var poClient = await GetPetOwnerClientAsync();
        var response = await poClient.GetAsync("/audit-logs");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── Owner management (Admin only for write operations) ────────────────────

    [Fact]
    public async Task CreateOwner_AsVeterinarian_Returns403()
    {
        var vetClient = await GetVetClientAsync();
        var request = new VeterinaryClinic.Application.Owners.Dtos.CreateOwnerRequest
        {
            FirstName = "Illegal",
            LastName = "Owner",
            Phone = "555-0000"
        };
        var response = await vetClient.PostAsJsonAsync("/owners", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateOwner_AsPetOwner_Returns403()
    {
        var poClient = await GetPetOwnerClientAsync();
        var request = new VeterinaryClinic.Application.Owners.Dtos.CreateOwnerRequest
        {
            FirstName = "Illegal",
            LastName = "Owner2",
            Phone = "555-0001"
        };
        var response = await poClient.PostAsJsonAsync("/owners", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteOwner_AsVeterinarian_Returns403()
    {
        var adminClient = await GetAdminClientAsync();
        var owner = await CreateOwnerAsync(adminClient, "Target", "Owner");

        var vetClient = await GetVetClientAsync();
        var response = await vetClient.DeleteAsync($"/owners/{owner.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteOwner_AsPetOwner_Returns403()
    {
        var adminClient = await GetAdminClientAsync();
        var owner = await CreateOwnerAsync(adminClient, "Target2", "Owner");

        var poClient = await GetPetOwnerClientAsync();
        var response = await poClient.DeleteAsync($"/owners/{owner.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── Appointment rollback (Admin only) ─────────────────────────────────────

    [Fact]
    public async Task Rollback_AsVeterinarian_Returns403()
    {
        var adminToken = await RegisterAndGetTokenAsync(
            "Admin", "Roll", "rbac-roll-admin", "AdminPass!1", Role.Admin);
        var adminId = GetUserIdFromToken(adminToken);
        var adminClient = CreateAuthenticatedClient(adminToken);

        // Create appointment and advance to CheckedIn so rollback is applicable
        var owner = await CreateOwnerAsync(adminClient);
        var pet = await CreatePetAsync(adminClient, owner.Id);
        var appointment = await CreateAppointmentAsync(adminClient, pet.Id, adminId);
        await TransitionAsync(adminClient, appointment.Id, AppointmentStatus.CheckedIn);

        var vetClient = await GetVetClientAsync();
        var response = await vetClient.PostAsJsonAsync(
            $"/appointments/{appointment.Id}/rollback", new { }, JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Rollback_AsPetOwner_Returns403()
    {
        var adminToken = await RegisterAndGetTokenAsync(
            "Admin", "Roll2", "rbac-roll2-admin", "AdminPass!1", Role.Admin);
        var adminId = GetUserIdFromToken(adminToken);
        var adminClient = CreateAuthenticatedClient(adminToken);

        var owner = await CreateOwnerAsync(adminClient);
        var pet = await CreatePetAsync(adminClient, owner.Id);
        var appointment = await CreateAppointmentAsync(adminClient, pet.Id, adminId);
        await TransitionAsync(adminClient, appointment.Id, AppointmentStatus.CheckedIn);

        var poClient = await GetPetOwnerClientAsync();
        var response = await poClient.PostAsJsonAsync(
            $"/appointments/{appointment.Id}/rollback", new { }, JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── Medication management (Admin only for write) ───────────────────────────

    [Fact]
    public async Task CreateMedication_AsVeterinarian_Returns403()
    {
        var vetClient = await GetVetClientAsync();
        var request = new VeterinaryClinic.Application.Inventory.Dtos.CreateMedicationRequest
        {
            Name = "IllegalMed",
            Unit = "mg",
            CurrentStock = 10,
            UnitPrice = 5m
        };
        var response = await vetClient.PostAsJsonAsync("/medications", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── List endpoints ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetOwners_AsVeterinarian_Returns200()
    {
        // GET /owners is allowed for Veterinarian role
        var vetClient = await GetVetClientAsync();
        var response = await vetClient.GetAsync("/owners");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetOwners_AsPetOwner_Returns403()
    {
        // GET /owners is NOT allowed for PetOwner role (they can only GET their own owner record)
        var poClient = await GetPetOwnerClientAsync();
        var response = await poClient.GetAsync("/owners");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
