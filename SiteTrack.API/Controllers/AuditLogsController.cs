using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace SiteTrack.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AuditLogsController(IAuditService auditService) : BaseController
    {
        /// <summary>Gets paginated, filtered audit logs (Admin only).</summary>
        [ProducesResponseType(typeof(PageResult<AuditLogResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [HttpGet]
        public async Task<ActionResult<PageResult<AuditLogResponseDto>>> GetAuditLogs(
            [FromQuery] AuditLogQueryParameters parameters)
        {
            var result = await auditService.GetAuditLogsAsync(parameters);

            return Ok(result);
        }
    }
}
