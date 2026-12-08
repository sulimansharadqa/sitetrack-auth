using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;
using System.Threading.Tasks;

namespace sitetrack_02.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DashboardController(IDashboardService dashboardService) : ControllerBase
    {
        // GET /api/dashboard/kpis (Role-scoped 4 KPI cards — FR-25, FR-27)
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
