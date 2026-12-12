using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;

namespace SiteTrack.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DashboardController(IDashboardService dashboardService) : ControllerBase
    {
        // GET /api/dashboard/kpis (Role-scoped 4 KPI cards — FR-25, FR-27)
        /// <summary>Gets the 4 role-scoped dashboard KPI cards (Active Projects, Overdue Tasks, Open Snags, Average Progress %).</summary>
        [ProducesResponseType(typeof(DashboardKpisDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [HttpGet("kpis")]
        public async Task<ActionResult<DashboardKpisDto>> GetKpis()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedException("Invalid user token.");

            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var result = await dashboardService.GetKpisAsync(userId, role);
            return Ok(result);
        }

        // GET /api/dashboard/charts (Role-scoped weekly task velocity & open snags by severity — FR-26, FR-27)
        /// <summary>Gets the 2 role-scoped dashboard charts (8-week completed tasks &amp; open snags by severity per project).</summary>
        [ProducesResponseType(typeof(DashboardChartsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [HttpGet("charts")]
        public async Task<ActionResult<DashboardChartsDto>> GetCharts()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedException("Invalid user token.");

            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var result = await dashboardService.GetChartsAsync(userId, role);
            return Ok(result);
        }
    }
}
