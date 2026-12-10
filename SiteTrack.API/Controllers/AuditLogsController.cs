using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace sitetrack_02.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AuditLogsController(IAuditService auditService) : BaseController
    {
        [HttpGet]
        public async Task<ActionResult<PageResult<AuditLogResponseDto>>> GetAuditLogs(
            [FromQuery] AuditLogQueryParameters parameters)
        {
            var result = await auditService.GetAuditLogsAsync(parameters);

            return Ok(result);
        }
    }
}
