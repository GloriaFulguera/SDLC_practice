using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Audit;
using VeterinaryClinic.Application.Audit.Dtos;

namespace VeterinaryClinic.API.Controllers;

/// <summary>
/// Read-only audit log endpoint. Restricted to the Admin role.
/// </summary>
[ApiController]
[Route("audit-logs")]
[Authorize(Roles = "Admin")]
public sealed class AuditLogController : ControllerBase
{
    private readonly IAuditLogQueryService _queryService;

    public AuditLogController(IAuditLogQueryService queryService)
    {
        ArgumentNullException.ThrowIfNull(queryService);
        _queryService = queryService;
    }

    /// <summary>
    /// Returns audit log entries. When <paramref name="appointmentId"/> is supplied the
    /// results are filtered to that appointment (ordered chronologically); otherwise all
    /// entries are returned newest-first.
    /// </summary>
    /// <param name="appointmentId">Optional appointment filter.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">List of audit log entries.</response>
    /// <response code="401">No valid JWT provided.</response>
    /// <response code="403">Caller does not have Admin role.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AuditLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? appointmentId,
        CancellationToken ct)
    {
        if (appointmentId.HasValue)
        {
            var filtered = await _queryService.GetByAppointmentIdAsync(appointmentId.Value, ct);
            return Ok(filtered);
        }

        var logs = await _queryService.GetAllAsync(ct);
        return Ok(logs);
    }
}
