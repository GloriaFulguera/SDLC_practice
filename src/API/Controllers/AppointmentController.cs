using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Application.Appointments.Dtos;

namespace VeterinaryClinic.API.Controllers;

/// <summary>
/// Endpoints for appointment CRUD, state transitions, and line-item management.
/// </summary>
[ApiController]
[Route("appointments")]
[Authorize]
public sealed class AppointmentController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentController(IAppointmentService appointmentService)
    {
        ArgumentNullException.ThrowIfNull(appointmentService);
        _appointmentService = appointmentService;
    }

    // ── GET /appointments ─────────────────────────────────────────────────────

    /// <summary>
    /// Returns all appointments with their line items.
    /// </summary>
    /// <response code="200">List of appointments.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin or Veterinarian role.</response>
    [HttpGet]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(IReadOnlyList<AppointmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var appointments = await _appointmentService.GetAllAsync(ct);
        return Ok(appointments);
    }

    // ── GET /appointments/{id} ────────────────────────────────────────────────

    /// <summary>
    /// Returns a single appointment by Id, including all attached line items and the
    /// computed total amount. This endpoint also serves as the implicit MVP invoice.
    /// </summary>
    /// <response code="200">Appointment found.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    /// <response code="404">Appointment not found.</response>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Veterinarian,PetOwner")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            var appointment = await _appointmentService.GetByIdAsync(id, ct);
            return Ok(appointment);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    // ── POST /appointments ────────────────────────────────────────────────────

    /// <summary>
    /// Schedules a new appointment. The appointment is created with
    /// <c>Scheduled</c> status. Fails with 422 if the referenced pet is unavailable
    /// (soft-deleted or non-existent).
    /// </summary>
    /// <response code="201">Appointment created.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="422">Referenced pet is unavailable for scheduling.</response>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateAppointmentRequest request,
        CancellationToken ct)
    {
        try
        {
            var appointment = await _appointmentService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, appointment);
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
    }

    // ── GET /pets/{petId}/appointments ────────────────────────────────────────

    /// <summary>
    /// Returns all appointments for the specified pet, ordered by scheduled date descending.
    /// </summary>
    /// <response code="200">List of appointments for the pet.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    [HttpGet("~/pets/{petId:guid}/appointments")]
    [Authorize(Roles = "Admin,Veterinarian,PetOwner")]
    [ProducesResponseType(typeof(IReadOnlyList<AppointmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByPetId(Guid petId, CancellationToken ct)
    {
        var appointments = await _appointmentService.GetByPetIdAsync(petId, ct);
        return Ok(appointments);
    }

    // ── POST /appointments/{id}/transition ────────────────────────────────────

    /// <summary>
    /// Transitions the appointment to the specified status.
    /// All transition guards are enforced by the state machine.
    /// </summary>
    /// <response code="200">Transition succeeded; returns updated appointment.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    /// <response code="404">Appointment not found.</response>
    /// <response code="422">Transition is not permitted (state machine guard failed).</response>
    [HttpPost("{id:guid}/transition")]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Transition(
        Guid id,
        [FromBody] TransitionRequest request,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized();

        var isAdmin = User.IsInRole("Admin");

        try
        {
            var appointment = await _appointmentService.TransitionAsync(id, request, userId.Value, isAdmin, ct);
            return Ok(appointment);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
    }

    // ── POST /appointments/{id}/rollback ──────────────────────────────────────

    /// <summary>
    /// Rolls back the appointment one step on the main chain. Admin only.
    /// </summary>
    /// <response code="200">Rollback succeeded; returns updated appointment.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="404">Appointment not found.</response>
    /// <response code="422">Rollback is not permitted from the current status.</response>
    [HttpPost("{id:guid}/rollback")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Rollback(Guid id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var appointment = await _appointmentService.RollbackAsync(id, userId.Value, isAdmin: true, ct);
            return Ok(appointment);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
    }

    // ── POST /appointments/{id}/line-items ────────────────────────────────────

    /// <summary>
    /// Adds a new line item (service or medication charge) to the appointment.
    /// </summary>
    /// <response code="201">Line item added; returns updated appointment.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    /// <response code="404">Appointment not found.</response>
    /// <response code="422">Appointment is in a terminal state (Closed or Cancelled).</response>
    [HttpPost("{id:guid}/line-items")]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AddLineItem(
        Guid id,
        [FromBody] AddLineItemRequest request,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var appointment = await _appointmentService.AddLineItemAsync(id, request, userId.Value, ct);
            return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, appointment);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
    }

    // ── DELETE /appointments/{id}/line-items/{itemId} ─────────────────────────

    /// <summary>
    /// Removes a line item from the appointment.
    /// </summary>
    /// <response code="204">Line item removed.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    /// <response code="404">Appointment or line item not found.</response>
    /// <response code="422">Appointment is in a terminal state (Closed or Cancelled).</response>
    [HttpDelete("{id:guid}/line-items/{itemId:guid}")]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RemoveLineItem(
        Guid id,
        Guid itemId,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            await _appointmentService.DeleteLineItemAsync(id, itemId, userId.Value, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Extracts the current user's Id from the JWT <c>sub</c> claim.
    /// Returns <see langword="null"/> if the claim is missing or cannot be parsed.
    /// </summary>
    private Guid? GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}
