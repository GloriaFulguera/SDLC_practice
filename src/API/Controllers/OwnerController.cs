using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Owners;
using VeterinaryClinic.Application.Owners.Dtos;

namespace VeterinaryClinic.API.Controllers;

/// <summary>
/// CRUD endpoints for pet owners. Deleted owners are soft-deleted and excluded from
/// active queries while their historical appointment and medical data is preserved.
/// </summary>
[ApiController]
[Route("owners")]
[Authorize]
public sealed class OwnerController : ControllerBase
{
    private readonly IOwnerService _ownerService;

    public OwnerController(IOwnerService ownerService)
    {
        ArgumentNullException.ThrowIfNull(ownerService);
        _ownerService = ownerService;
    }

    /// <summary>
    /// Returns all active (non-deleted) owners.
    /// </summary>
    /// <response code="200">List of owners.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin or Veterinarian role.</response>
    [HttpGet]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(IReadOnlyList<OwnerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var owners = await _ownerService.GetAllAsync(ct);
        return Ok(owners);
    }

    /// <summary>
    /// Returns a single active owner by Id.
    /// PetOwners may only access their own record; role enforcement at the data layer
    /// requires a User↔Owner linkage (not yet modelled — currently any authenticated
    /// PetOwner may read by Id).
    /// </summary>
    /// <response code="200">Owner found.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    /// <response code="404">Owner not found or has been soft-deleted.</response>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Veterinarian,PetOwner")]
    [ProducesResponseType(typeof(OwnerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            var owner = await _ownerService.GetByIdAsync(id, ct);
            return Ok(owner);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Creates a new owner.
    /// </summary>
    /// <response code="201">Owner created.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(OwnerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CreateOwnerRequest request, CancellationToken ct)
    {
        var owner = await _ownerService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = owner.Id }, owner);
    }

    /// <summary>
    /// Updates an existing owner's details. All fields are optional — only provided
    /// non-null values are applied.
    /// </summary>
    /// <response code="200">Owner updated.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="404">Owner not found or has been soft-deleted.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(OwnerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateOwnerRequest request,
        CancellationToken ct)
    {
        try
        {
            var owner = await _ownerService.UpdateAsync(id, request, ct);
            return Ok(owner);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Soft-deletes an owner. The owner is flagged as deleted and excluded from
    /// active queries; all historical data is preserved.
    /// </summary>
    /// <response code="204">Owner soft-deleted.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="404">Owner not found or already deleted.</response>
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
            await _ownerService.SoftDeleteAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
