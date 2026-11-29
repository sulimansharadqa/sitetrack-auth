
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;

namespace sitetrack_02.API.Controllers
{
    [Route("api")]
    [ApiController]
    [Authorize]
    public class DailyReportsController(
        IDailyReportService dailyReportService) : ControllerBase
    {
        // Creates a daily report for a project
        [HttpPost("projects/{projectId:int}/daily-reports")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<DailyReportResponseDto>> Create(
            int projectId,
            [FromForm] CreateDailyReportDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var createdReport = await dailyReportService.CreateAsync(
                projectId,
                dto,
                currentUserId,
                currentUserRole);

            return Created(
                $"/api/projects/{projectId}/daily-reports/{createdReport.Id}",
                createdReport);
        }

        private int GetCurrentUserId()
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                throw new UnauthorizedException(
                    "User ID is missing or invalid in authentication token.");
            }

            return userId;
        }

        private string GetCurrentUserRole()
        {
            return User.FindFirstValue(ClaimTypes.Role)
                ?? string.Empty;
        }
    }
}
