using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Appointments;
using VeterinaryClinic.Application.Appointments.Dtos;

namespace VeterinaryClinic.API.Controllers;

/// <summary>
/// CRUD endpoints for appointments. State transition endpoints are added in Increment 13.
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
}
