using System.Net;
using System.Net.Http.Json;
using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Application.Owners.Dtos;
using VeterinaryClinic.Application.Pets.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Users;

namespace IntegrationTests;

/// <summary>
/// Integration tests that verify soft-delete behaviour for Owner and Pet entities:
/// <list type="bullet">
///   <item>Soft-deleted Owner/Pet disappear from active list and detail endpoints.</item>
///   <item>Historical appointment data remains intact after soft-delete (TASK.md § 5).</item>
/// </list>
/// </summary>
[Trait("Category", "Integration")]
public class SoftDeleteTests : IntegrationTestBase, IClassFixture<VeterinaryClinicWebApplicationFactory>
{
    public SoftDeleteTests(VeterinaryClinicWebApplicationFactory factory) : base(factory) { }

    // ── Owner soft-delete ─────────────────────────────────────────────────────

    [Fact]
    public async Task SoftDeleteOwner_OwnerExcludedFromList()
    {
        var token = await RegisterAndGetTokenAsync(
            "Admin", "Del", "owner-del-admin", "AdminPass!1", Role.Admin);
        var adminClient = CreateAuthenticatedClient(token);

        var owner = await CreateOwnerAsync(adminClient, "John", "Doe");

        // Owner appears in the list before deletion
        var beforeDelete = await adminClient.GetAsync("/owners");
        var listBefore = await beforeDelete.Content.ReadFromJsonAsync<List<OwnerResponse>>(JsonOptions);
        Assert.Contains(listBefore!, o => o.Id == owner.Id);

        // Soft-delete
        var deleteResponse = await adminClient.DeleteAsync($"/owners/{owner.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Owner must NOT appear in the list after deletion
        var afterDelete = await adminClient.GetAsync("/owners");
        var listAfter = await afterDelete.Content.ReadFromJsonAsync<List<OwnerResponse>>(JsonOptions);
        Assert.DoesNotContain(listAfter!, o => o.Id == owner.Id);
    }

    [Fact]
    public async Task SoftDeleteOwner_GetByIdReturns404()
    {
        var token = await RegisterAndGetTokenAsync(
            "Admin", "Del2", "owner-del2-admin", "AdminPass!1", Role.Admin);
        var adminClient = CreateAuthenticatedClient(token);

        var owner = await CreateOwnerAsync(adminClient, "Jane", "Smith");

        await adminClient.DeleteAsync($"/owners/{owner.Id}");

        // GET by Id should return 404 for a soft-deleted owner
        var response = await adminClient.GetAsync($"/owners/{owner.Id}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SoftDeleteOwner_AppointmentHistoryPreserved()
    {
        var token = await RegisterAndGetTokenAsync(
            "Admin", "Hist", "owner-hist-admin", "AdminPass!1", Role.Admin);
        var adminId = GetUserIdFromToken(token);
        var adminClient = CreateAuthenticatedClient(token);

        // Create the full chain: owner → pet → appointment
        var owner = await CreateOwnerAsync(adminClient, "History", "Owner");
        var pet = await CreatePetAsync(adminClient, owner.Id);
        var appointment = await CreateAppointmentAsync(adminClient, pet.Id, adminId);

        // Soft-delete the owner
        await adminClient.DeleteAsync($"/owners/{owner.Id}");

        // The appointment must still be retrievable (history preserved)
        var apptResponse = await adminClient.GetAsync($"/appointments/{appointment.Id}");
        Assert.Equal(HttpStatusCode.OK, apptResponse.StatusCode);

        var appt = await apptResponse.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.NotNull(appt);
        Assert.Equal(appointment.Id, appt.Id);
        Assert.Equal(pet.Id, appt.PetId);
    }

    // ── Pet soft-delete ───────────────────────────────────────────────────────

    [Fact]
    public async Task SoftDeletePet_PetExcludedFromList()
    {
        var token = await RegisterAndGetTokenAsync(
            "Admin", "PetDel", "pet-del-admin", "AdminPass!1", Role.Admin);
        var adminClient = CreateAuthenticatedClient(token);

        var owner = await CreateOwnerAsync(adminClient);
        var pet = await CreatePetAsync(adminClient, owner.Id, "Buddy");

        // Pet appears in the list before deletion
        var beforeDelete = await adminClient.GetAsync("/pets");
        var listBefore = await beforeDelete.Content.ReadFromJsonAsync<List<PetResponse>>(JsonOptions);
        Assert.Contains(listBefore!, p => p.Id == pet.Id);

        // Soft-delete the pet
        var deleteResponse = await adminClient.DeleteAsync($"/pets/{pet.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Pet must NOT appear in the list after deletion
        var afterDelete = await adminClient.GetAsync("/pets");
        var listAfter = await afterDelete.Content.ReadFromJsonAsync<List<PetResponse>>(JsonOptions);
        Assert.DoesNotContain(listAfter!, p => p.Id == pet.Id);
    }

    [Fact]
    public async Task SoftDeletePet_GetByIdReturns404()
    {
        var token = await RegisterAndGetTokenAsync(
            "Admin", "PetDel2", "pet-del2-admin", "AdminPass!1", Role.Admin);
        var adminClient = CreateAuthenticatedClient(token);

        var owner = await CreateOwnerAsync(adminClient);
        var pet = await CreatePetAsync(adminClient, owner.Id, "MaxPet");

        await adminClient.DeleteAsync($"/pets/{pet.Id}");

        var response = await adminClient.GetAsync($"/pets/{pet.Id}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SoftDeletePet_AppointmentHistoryPreserved()
    {
        var token = await RegisterAndGetTokenAsync(
            "Admin", "PetHist", "pet-hist-admin", "AdminPass!1", Role.Admin);
        var adminId = GetUserIdFromToken(token);
        var adminClient = CreateAuthenticatedClient(token);

        var owner = await CreateOwnerAsync(adminClient);
        var pet = await CreatePetAsync(adminClient, owner.Id, "PetWithHistory");
        var appointment = await CreateAppointmentAsync(adminClient, pet.Id, adminId);

        // Advance to a non-trivial state before soft-deleting the pet
        await TransitionAsync(adminClient, appointment.Id, AppointmentStatus.CheckedIn);

        // Soft-delete the pet
        await adminClient.DeleteAsync($"/pets/{pet.Id}");

        // The appointment must still be accessible with its full status
        var apptResponse = await adminClient.GetAsync($"/appointments/{appointment.Id}");
        Assert.Equal(HttpStatusCode.OK, apptResponse.StatusCode);

        var appt = await apptResponse.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.NotNull(appt);
        Assert.Equal("CheckedIn", appt.Status);
        Assert.Equal(pet.Id, appt.PetId);
    }

    [Fact]
    public async Task ScheduleForSoftDeletedPet_Returns422()
    {
        var token = await RegisterAndGetTokenAsync(
            "Admin", "SoftSched", "soft-sched-admin", "AdminPass!1", Role.Admin);
        var adminId = GetUserIdFromToken(token);
        var adminClient = CreateAuthenticatedClient(token);

        var owner = await CreateOwnerAsync(adminClient);
        var pet = await CreatePetAsync(adminClient, owner.Id, "GhostPet");

        // Soft-delete the pet first
        await adminClient.DeleteAsync($"/pets/{pet.Id}");

        // Attempting to schedule an appointment for the deleted pet must return 422
        var request = new VeterinaryClinic.Application.Appointments.Dtos.CreateAppointmentRequest
        {
            PetId = pet.Id,
            VeterinarianId = adminId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1)
        };
        var response = await adminClient.PostAsJsonAsync("/appointments", request, JsonOptions);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
