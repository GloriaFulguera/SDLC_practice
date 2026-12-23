using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.MedicalRecords;
using VeterinaryClinic.Application.MedicalRecords.Dtos;

namespace VeterinaryClinic.API.Controllers;

/// <summary>
/// Endpoints for creating, reading, and updating medical records.
/// All write operations require Veterinarian or Admin role.
/// Read operations are accessible to Veterinarian, Admin, and PetOwner.
/// </summary>
[ApiController]
[Route("appointments/{appointmentId:guid}/medical-record")]
[Authorize]
public sealed class MedicalRecordController : ControllerBase
{
    private readonly IMedicalRecordService _medicalRecordService;

    public MedicalRecordController(IMedicalRecordService medicalRecordService)
    {
        ArgumentNullException.ThrowIfNull(medicalRecordService);
        _medicalRecordService = medicalRecordService;
    }

    // ── GET /appointments/{appointmentId}/medical-record ──────────────────────

    /// <summary>
    /// Returns the medical record for the specified appointment.
    /// </summary>
    /// <response code="200">Medical record found.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    /// <response code="404">No medical record found for the appointment.</response>
    [HttpGet]
    [Authorize(Roles = "Admin,Veterinarian,PetOwner")]
    [ProducesResponseType(typeof(MedicalRecordResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByAppointmentId(Guid appointmentId, CancellationToken ct)
    {
        try
        {
            var record = await _medicalRecordService.GetByAppointmentIdAsync(appointmentId, ct);
            return Ok(record);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    // ── POST /appointments/{appointmentId}/medical-record ─────────────────────

    /// <summary>
    /// Creates a new medical record for the specified appointment.
    /// Fails with 422 if the appointment is in <c>Closed</c> status or a record already exists.
    /// </summary>
    /// <response code="201">Medical record created.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Veterinarian or Admin role.</response>
    /// <response code="404">Appointment not found.</response>
    /// <response code="422">Appointment is Closed, or a medical record already exists.</response>
    [HttpPost]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(MedicalRecordResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        Guid appointmentId,
        [FromBody] CreateMedicalRecordRequest request,
        CancellationToken ct)
    {
        try
        {
            var record = await _medicalRecordService.CreateAsync(appointmentId, request, ct);
            return CreatedAtAction(
                nameof(GetByAppointmentId),
                new { appointmentId },
                record);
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

    // ── PUT /appointments/{appointmentId}/medical-record ──────────────────────

    /// <summary>
    /// Updates the existing medical record for the specified appointment.
    /// Only non-null, non-whitespace values are applied (partial update semantics).
    /// Fails with 422 if the appointment is in <c>Closed</c> status.
    /// </summary>
    /// <response code="200">Medical record updated.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Veterinarian or Admin role.</response>
    /// <response code="404">Appointment or medical record not found.</response>
    /// <response code="422">Appointment is Closed.</response>
    [HttpPut]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(MedicalRecordResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        Guid appointmentId,
        [FromBody] UpdateMedicalRecordRequest request,
        CancellationToken ct)
    {
        try
        {
            var record = await _medicalRecordService.UpdateAsync(appointmentId, request, ct);
            return Ok(record);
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

    // ── GET /pets/{petId}/medical-history ─────────────────────────────────────

    /// <summary>
    /// Returns all medical records for the specified pet across all appointments,
    /// ordered by recorded date descending.
    /// Records are returned even when the pet has been soft-deleted.
    /// </summary>
    /// <response code="200">List of medical records (may be empty).</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    [HttpGet("~/pets/{petId:guid}/medical-history")]
    [Authorize(Roles = "Admin,Veterinarian,PetOwner")]
    [ProducesResponseType(typeof(IReadOnlyList<MedicalRecordResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMedicalHistory(Guid petId, CancellationToken ct)
    {
        var records = await _medicalRecordService.GetByPetIdAsync(petId, ct);
        return Ok(records);
    }
}
