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
    [HttpPost("trigger-overdue-check")]
    public IActionResult TriggerOverdueCheck()
    {
        var jobId = backgroundJobClient.Enqueue<OverdueTasksJob>(job => job.ExecuteAsync());
        return Ok(new { message = "Overdue tasks job enqueued.", jobId });
    }

    [HttpPost("trigger-missing-reports")]
    public IActionResult TriggerMissingReports()
    {
        var jobId = backgroundJobClient.Enqueue<MissingDailyReportJob>(job => job.ExecuteAsync());
        return Ok(new { message = "Missing daily report job enqueued.", jobId });
    }

    [HttpPost("trigger-weekly-summary")]
    public IActionResult TriggerWeeklySummary()
    {
        var jobId = backgroundJobClient.Enqueue<WeeklySummaryJob>(job => job.ExecuteAsync());
        return Ok(new { message = "Weekly summary job enqueued.", jobId });
    }
}
