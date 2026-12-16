using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace SiteTrack.API.Controllers
{
    [Route("api")]
    [ApiController]
    [Authorize]
    public class DailyReportsController(
        IDailyReportService dailyReportService) : BaseController
    {
        // Creates a daily report for a project.
        /// <summary>Submits a daily site report with 1 to 6 photos (&lt;= 2 MB each). One per project/author/day; Admin is blocked (403).</summary>
        [ProducesResponseType(typeof(DailyReportResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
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
        /// <summary>Gets daily reports for a project ordered newest first.</summary>
        [ProducesResponseType(typeof(List<DailyReportResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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

        // Gets which of my active projects already have today's report.
        /// <summary>
        /// Lists my active projects with whether today's report (Amman date) is already submitted.
        /// </summary>
        /// <remarks>
        /// Site Engineers: member projects. Project Managers: managed projects. Admin: empty list.
        /// </remarks>
        [ProducesResponseType(typeof(List<TodayReportStatusDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [HttpGet("daily-reports/my/today")]
        public async Task<ActionResult<List<TodayReportStatusDto>>> GetMyToday()
        {
            var status = await dailyReportService.GetMyTodayAsync(
                GetCurrentUserId(),
                GetCurrentUserRole());

            return Ok(status);
        }

        // Gets a single daily report by ID.
        /// <summary>Gets a single daily report with full-size photo URLs.</summary>
        [ProducesResponseType(typeof(DailyReportResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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
