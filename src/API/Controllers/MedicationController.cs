using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Inventory;
using VeterinaryClinic.Application.Inventory.Dtos;

namespace VeterinaryClinic.API.Controllers;

/// <summary>
/// CRUD endpoints for the medication inventory.
/// Admins manage stock and catalog; Veterinarians and other authenticated
/// users may read the active inventory to reference medications on line items.
/// </summary>
[ApiController]
[Route("medications")]
[Authorize]
public sealed class MedicationController : ControllerBase
{
    private readonly IMedicationService _medicationService;

    public MedicationController(IMedicationService medicationService)
    {
        ArgumentNullException.ThrowIfNull(medicationService);
        _medicationService = medicationService;
    }

    /// <summary>
    /// Returns all active medications.
    /// </summary>
    /// <response code="200">List of active medications.</response>
    /// <response code="401">No valid JWT provided.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MedicationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var medications = await _medicationService.GetAllAsync(ct);
        return Ok(medications);
    }

    /// <summary>
    /// Returns a single medication by Id, regardless of its active status.
    /// </summary>
    /// <response code="200">Medication found.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="404">Medication not found.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MedicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            var medication = await _medicationService.GetByIdAsync(id, ct);
            return Ok(medication);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Creates a new medication in the inventory.
    /// </summary>
    /// <response code="201">Medication created.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="409">A medication with the same name already exists.</response>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(MedicationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateMedicationRequest request, CancellationToken ct)
    {
        try
        {
            var medication = await _medicationService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = medication.Id }, medication);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Updates an existing medication's details. All fields are optional.
    /// </summary>
    /// <response code="200">Medication updated.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="404">Medication not found.</response>
    /// <response code="409">New name conflicts with an existing medication.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(MedicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateMedicationRequest request,
        CancellationToken ct)
    {
        try
        {
            var medication = await _medicationService.UpdateAsync(id, request, ct);
            return Ok(medication);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Permanently deletes a medication from the inventory.
    /// </summary>
    /// <response code="204">Medication deleted.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="404">Medication not found.</response>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try
        {
            await _medicationService.DeleteAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Adjusts the stock quantity for a medication.
    /// A positive adjustment adds stock; a negative adjustment removes stock.
    /// Stock cannot go below zero.
    /// </summary>
    /// <response code="200">Stock adjusted; returns updated medication.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="404">Medication not found.</response>
    /// <response code="422">Adjustment would result in negative stock.</response>
    [HttpPatch("{id:guid}/stock")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(MedicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AdjustStock(
        Guid id,
        [FromBody] AdjustStockRequest request,
        CancellationToken ct)
    {
        try
        {
            var medication = await _medicationService.AdjustStockAsync(id, request.Adjustment, ct);
            return Ok(medication);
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
