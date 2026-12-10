
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace sitetrack_02.API.Controllers
{
    [Route("api")]
    [ApiController]
    [Authorize]
    public class DailyReportsController(
        IDailyReportService dailyReportService) : BaseController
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

    }
}
