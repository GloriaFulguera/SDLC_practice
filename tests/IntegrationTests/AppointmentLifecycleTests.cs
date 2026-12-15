using System.Net;
using System.Net.Http.Json;
using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Application.Audit.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Users;

namespace IntegrationTests;

/// <summary>
/// Integration tests for the full appointment lifecycle and business-rule guards:
/// <list type="bullet">
///   <item>End-to-end flow: Scheduled → CheckedIn → InProgress → Ready → Paid → Closed</item>
///   <item>422 for invalid status skips</item>
///   <item>422 when transitioning to Paid with an outstanding balance</item>
///   <item>Admin rollback and audit log creation</item>
/// </list>
/// </summary>
[Trait("Category", "Integration")]
public class AppointmentLifecycleTests : IntegrationTestBase, IClassFixture<VeterinaryClinicWebApplicationFactory>
{
    public AppointmentLifecycleTests(VeterinaryClinicWebApplicationFactory factory) : base(factory) { }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Registers an Admin user and returns an authenticated HttpClient plus the
    /// admin's UserId (extracted from the JWT token).
    /// </summary>
    private async Task<(HttpClient Client, Guid UserId)> SetupAdminAsync()
    {
        var token = await RegisterAndGetTokenAsync(
            "Admin", "User", "lifecycle-admin", "AdminPass!1", Role.Admin);
        return (CreateAuthenticatedClient(token), GetUserIdFromToken(token));
    }

    /// <summary>
    /// Creates the standard chain: Admin → Owner → Pet → Appointment.
    /// Returns the appointment and the admin client.
    /// </summary>
    private async Task<(HttpClient AdminClient, AppointmentResponse Appointment)>
        SetupAppointmentAsync()
    {
        var (adminClient, adminId) = await SetupAdminAsync();
        var owner = await CreateOwnerAsync(adminClient);
        var pet = await CreatePetAsync(adminClient, owner.Id);
        var appointment = await CreateAppointmentAsync(adminClient, pet.Id, adminId);
        return (adminClient, appointment);
    }

    // ── Full lifecycle ────────────────────────────────────────────────────────

    [Fact]
    public async Task FullLifecycle_ScheduledToClosedThroughAllSteps_Succeeds()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();
        var id = appointment.Id;

        // Initial status
        Assert.Equal("Scheduled", appointment.Status);

        // Scheduled → CheckedIn
        var r1 = await TransitionAsync(adminClient, id, AppointmentStatus.CheckedIn);
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        var a1 = await r1.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.Equal("CheckedIn", a1!.Status);

        // CheckedIn → InProgress
        var r2 = await TransitionAsync(adminClient, id, AppointmentStatus.InProgress);
        Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
        var a2 = await r2.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.Equal("InProgress", a2!.Status);

        // InProgress → Ready
        var r3 = await TransitionAsync(adminClient, id, AppointmentStatus.Ready);
        Assert.Equal(HttpStatusCode.OK, r3.StatusCode);
        var a3 = await r3.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.Equal("Ready", a3!.Status);

        // Ready → Paid (pendingBalance = 0 → no outstanding balance)
        var r4 = await TransitionAsync(adminClient, id, AppointmentStatus.Paid, pendingBalance: 0m);
        Assert.Equal(HttpStatusCode.OK, r4.StatusCode);
        var a4 = await r4.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.Equal("Paid", a4!.Status);

        // Paid → Closed
        var r5 = await TransitionAsync(adminClient, id, AppointmentStatus.Closed);
        Assert.Equal(HttpStatusCode.OK, r5.StatusCode);
        var a5 = await r5.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.Equal("Closed", a5!.Status);
    }

    // ── State machine guards ──────────────────────────────────────────────────

    [Fact]
    public async Task Transition_InvalidSkip_ScheduledToPaid_Returns422()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();

        // Appointment is Scheduled; jumping directly to Paid should be rejected
        var response = await TransitionAsync(adminClient, appointment.Id, AppointmentStatus.Paid);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Transition_ToPaid_WithPositiveBalance_Returns422()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();
        var id = appointment.Id;

        // Advance to Ready so the Paid transition is otherwise valid
        await TransitionAsync(adminClient, id, AppointmentStatus.CheckedIn);
        await TransitionAsync(adminClient, id, AppointmentStatus.InProgress);
        await TransitionAsync(adminClient, id, AppointmentStatus.Ready);

        // Paid transition with an outstanding balance must fail
        var response = await TransitionAsync(
            adminClient, id, AppointmentStatus.Paid, pendingBalance: 50m);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Transition_CancelFromInProgress_Returns422()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();
        var id = appointment.Id;

        await TransitionAsync(adminClient, id, AppointmentStatus.CheckedIn);
        await TransitionAsync(adminClient, id, AppointmentStatus.InProgress);

        // Cancellation is not permitted once InProgress has started
        var response = await TransitionAsync(
            adminClient, id, AppointmentStatus.Cancelled,
            cancellationReason: "Changed mind");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Transition_CancelFromScheduled_Succeeds()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();

        // Cancellation is allowed from Scheduled (before InProgress)
        var response = await TransitionAsync(
            adminClient, appointment.Id, AppointmentStatus.Cancelled,
            cancellationReason: "Owner request");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.Equal("Cancelled", body!.Status);
    }

    // ── Rollback ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Rollback_AsAdmin_Succeeds()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();
        var id = appointment.Id;

        // Advance to CheckedIn
        await TransitionAsync(adminClient, id, AppointmentStatus.CheckedIn);

        // Admin rollback: CheckedIn → Scheduled
        var rollbackResponse = await adminClient.PostAsJsonAsync(
            $"/appointments/{id}/rollback", new { }, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, rollbackResponse.StatusCode);
        var rolled = await rollbackResponse.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.Equal("Scheduled", rolled!.Status);
    }

    // ── Line items ────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddLineItem_IncreasesTotalAmount_AndAuditLogUpdated()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();
        var id = appointment.Id;

        Assert.Equal(0m, appointment.TotalAmount);

        // Add a line item
        var lineItemRequest = new AddLineItemRequest
        {
            Description = "Consultation fee",
            Type = VeterinaryClinic.Domain.Appointments.LineItemType.Service,
            UnitPrice = 75.00m,
            Quantity = 1
        };
        var addResponse = await adminClient.PostAsJsonAsync(
            $"/appointments/{id}/line-items", lineItemRequest, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, addResponse.StatusCode);

        // Verify updated total
        var getResponse = await adminClient.GetAsync($"/appointments/{id}");
        var updated = await getResponse.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOptions);
        Assert.Equal(75.00m, updated!.TotalAmount);

        // Verify audit log has an AmountChange entry
        var auditResponse = await adminClient.GetAsync($"/audit-logs?appointmentId={id}");
        Assert.Equal(System.Net.HttpStatusCode.OK, auditResponse.StatusCode);
        var auditLogs = await auditResponse.Content.ReadFromJsonAsync<List<AuditLogResponse>>(JsonOptions);
        Assert.Contains(auditLogs!, l => l.Action == "AmountChange");
    }

    [Fact]
    public async Task Transition_AuditLogEntryCreated_ForEachStatusChange()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();
        var id = appointment.Id;

        // Perform one transition
        await TransitionAsync(adminClient, id, AppointmentStatus.CheckedIn);

        // Audit log should have one StatusChange entry for this appointment
        var auditResponse = await adminClient.GetAsync($"/audit-logs?appointmentId={id}");
        Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);

        var logs = await auditResponse.Content.ReadFromJsonAsync<List<AuditLogResponse>>(JsonOptions);
        Assert.NotNull(logs);
        Assert.Contains(logs, l => l.Action == "StatusChange");
    }

    [Fact]
    public async Task Closed_IsTerminalState_NoFurtherTransitionsAllowed()
    {
        var (adminClient, appointment) = await SetupAppointmentAsync();
        var id = appointment.Id;

        // Advance to Closed
        await TransitionAsync(adminClient, id, AppointmentStatus.CheckedIn);
        await TransitionAsync(adminClient, id, AppointmentStatus.InProgress);
        await TransitionAsync(adminClient, id, AppointmentStatus.Ready);
        await TransitionAsync(adminClient, id, AppointmentStatus.Paid);
        await TransitionAsync(adminClient, id, AppointmentStatus.Closed);

        // Attempting any further transition from Closed must fail
        var response = await TransitionAsync(adminClient, id, AppointmentStatus.Paid);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
