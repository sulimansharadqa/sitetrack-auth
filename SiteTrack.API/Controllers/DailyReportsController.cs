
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
        // Creates a daily report for a project.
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

        // Gets all daily reports for a project.
        [HttpGet("projects/{projectId:int}/daily-reports")]
        public async Task<ActionResult<List<DailyReportResponseDto>>> GetProjectTimeline(
            int projectId)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var reports = await dailyReportService.GetProjectTimelineAsync(
                projectId,
                currentUserId,
                currentUserRole);

            return Ok(reports);
        }

        // Gets a single daily report by ID.
        [HttpGet("projects/{projectId:int}/daily-reports/{reportId:int}")]
        public async Task<ActionResult<DailyReportResponseDto>> GetById(
            int projectId,
            int reportId)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var report = await dailyReportService.GetByIdAsync(
                projectId,
                reportId,
                currentUserId,
                currentUserRole);

            return Ok(report);
        }

        // Gets the authenticated user's ID from the JWT token.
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

        // Gets the authenticated user's role from the JWT token.
        private string GetCurrentUserRole()
        {
            return User.FindFirstValue(ClaimTypes.Role)
                ?? string.Empty;
        }
    }
}
