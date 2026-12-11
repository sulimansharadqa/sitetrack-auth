using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Infra.BackgroundJobs;

namespace sitetrack_02.API.Controllers;

[ApiController]
[Route("api/admin/jobs")]
[Authorize(Roles = "Admin")]
public sealed class AdminJobsController(IBackgroundJobClient backgroundJobClient) : ControllerBase
{
    /// <summary>Immediately enqueues the corresponding Hangfire background job for demo/testing (Admin only).</summary>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [HttpPost("trigger-overdue-check")]
    public IActionResult TriggerOverdueCheck()
    {
        var jobId = backgroundJobClient.Enqueue<OverdueTasksJob>(job => job.ExecuteAsync());
        return Ok(new { message = "Overdue tasks job enqueued.", jobId });
    }

    /// <summary>Immediately enqueues the corresponding Hangfire background job for demo/testing (Admin only).</summary>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [HttpPost("trigger-missing-reports")]
    public IActionResult TriggerMissingReports()
    {
        var jobId = backgroundJobClient.Enqueue<MissingDailyReportJob>(job => job.ExecuteAsync());
        return Ok(new { message = "Missing daily report job enqueued.", jobId });
    }

    /// <summary>Immediately enqueues the corresponding Hangfire background job for demo/testing (Admin only).</summary>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [HttpPost("trigger-weekly-summary")]
    public IActionResult TriggerWeeklySummary()
    {
        var jobId = backgroundJobClient.Enqueue<WeeklySummaryJob>(job => job.ExecuteAsync());
        return Ok(new { message = "Weekly summary job enqueued.", jobId });
    }
}
