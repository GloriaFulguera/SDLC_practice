using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Prescriptions;
using VeterinaryClinic.Application.Prescriptions.Dtos;

namespace VeterinaryClinic.API.Controllers;

/// <summary>
/// Endpoints for creating and reading prescriptions.
/// All write operations require Veterinarian or Admin role.
/// Read operations are accessible to Veterinarian, Admin, and PetOwner.
/// </summary>
[ApiController]
[Route("appointments/{appointmentId:guid}/prescriptions")]
[Authorize]
public sealed class PrescriptionController : ControllerBase
{
    private readonly IPrescriptionService _prescriptionService;

    public PrescriptionController(IPrescriptionService prescriptionService)
    {
        ArgumentNullException.ThrowIfNull(prescriptionService);
        _prescriptionService = prescriptionService;
    }

    // ── GET /appointments/{appointmentId}/prescriptions ───────────────────────

    /// <summary>
    /// Returns all prescriptions for the specified appointment, ordered by issue date descending.
    /// </summary>
    /// <response code="200">List of prescriptions (may be empty).</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    [HttpGet]
    [Authorize(Roles = "Admin,Veterinarian,PetOwner")]
    [ProducesResponseType(typeof(IReadOnlyList<PrescriptionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByAppointmentId(Guid appointmentId, CancellationToken ct)
    {
        var prescriptions = await _prescriptionService.GetByAppointmentIdAsync(appointmentId, ct);
        return Ok(prescriptions);
    }

    // ── POST /appointments/{appointmentId}/prescriptions ──────────────────────

    /// <summary>
    /// Issues a new prescription for the specified appointment.
    /// The <c>PetId</c> is derived automatically from the appointment.
    /// Fails with 422 if the appointment is in <c>Closed</c> status.
    /// </summary>
    /// <response code="201">Prescription created.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Veterinarian or Admin role.</response>
    /// <response code="404">Appointment not found.</response>
    /// <response code="422">Appointment is Closed.</response>
    [HttpPost]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(PrescriptionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        Guid appointmentId,
        [FromBody] CreatePrescriptionRequest request,
        CancellationToken ct)
    {
        try
        {
            var prescription = await _prescriptionService.CreateAsync(appointmentId, request, ct);
            return CreatedAtAction(
                nameof(GetByAppointmentId),
                new { appointmentId },
                prescription);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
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
}
