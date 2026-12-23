using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Pets;
using VeterinaryClinic.Application.Pets.Dtos;

namespace VeterinaryClinic.API.Controllers;

/// <summary>
/// CRUD endpoints for pets. Deleted pets are soft-deleted and excluded from active
/// queries while their historical appointment and medical data is preserved.
/// </summary>
[ApiController]
[Route("pets")]
[Authorize]
public sealed class PetController : ControllerBase
{
    private readonly IPetService _petService;

    public PetController(IPetService petService)
    {
        ArgumentNullException.ThrowIfNull(petService);
        _petService = petService;
    }

    // ── GET /pets ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns all active (non-deleted) pets.
    /// </summary>
    /// <response code="200">List of pets.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin or Veterinarian role.</response>
    [HttpGet]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(IReadOnlyList<PetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var pets = await _petService.GetAllAsync(ct);
        return Ok(pets);
    }

    // ── GET /pets/{id} ────────────────────────────────────────────────────────

    /// <summary>
    /// Returns a single active pet by Id.
    /// </summary>
    /// <response code="200">Pet found.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    /// <response code="404">Pet not found or has been soft-deleted.</response>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Veterinarian")]
    [ProducesResponseType(typeof(PetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            var pet = await _petService.GetByIdAsync(id, ct);
            return Ok(pet);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    // ── GET /owners/{ownerId}/pets ────────────────────────────────────────────

    /// <summary>
    /// Returns all active pets belonging to the specified owner.
    /// </summary>
    /// <response code="200">List of pets for the owner.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have a permitted role.</response>
    [HttpGet("~/owners/{ownerId:guid}/pets")]
    [Authorize(Roles = "Admin,Veterinarian,PetOwner")]
    [ProducesResponseType(typeof(IReadOnlyList<PetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByOwnerId(Guid ownerId, CancellationToken ct)
    {
        var pets = await _petService.GetByOwnerIdAsync(ownerId, ct);
        return Ok(pets);
    }

    // ── POST /owners/{ownerId}/pets ───────────────────────────────────────────

    /// <summary>
    /// Creates a new pet for the specified owner.
    /// </summary>
    /// <response code="201">Pet created.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    [HttpPost("~/owners/{ownerId:guid}/pets")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PetResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        Guid ownerId,
        [FromBody] CreatePetRequest request,
        CancellationToken ct)
    {
        var pet = await _petService.CreateAsync(ownerId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = pet.Id }, pet);
    }

    // ── PUT /pets/{id} ────────────────────────────────────────────────────────

    /// <summary>
    /// Updates an existing pet's details. All fields are optional — only provided
    /// non-null values are applied.
    /// </summary>
    /// <response code="200">Pet updated.</response>
    /// <response code="400">Request body failed validation.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="404">Pet not found or has been soft-deleted.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdatePetRequest request,
        CancellationToken ct)
    {
        try
        {
            var pet = await _petService.UpdateAsync(id, request, ct);
            return Ok(pet);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    // ── DELETE /pets/{id} ─────────────────────────────────────────────────────

    /// <summary>
    /// Soft-deletes a pet. The pet is flagged as deleted and excluded from active
    /// queries; all historical data is preserved.
    /// </summary>
    /// <response code="204">Pet soft-deleted.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    /// <response code="404">Pet not found or already deleted.</response>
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
            await _petService.SoftDeleteAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
