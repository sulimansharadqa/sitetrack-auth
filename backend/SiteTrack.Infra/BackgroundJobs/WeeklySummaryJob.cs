using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SiteTrack.Core.Common;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Data;
using System.Net;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Infra.BackgroundJobs;

/// <summary>
/// FR-24: Weekly recurring job (Sunday morning) that sends one summary email per Active project
/// to its Project Manager (tasks done this week, overdue tasks, new & open snags).
/// </summary>
public sealed class WeeklySummaryJob(
    AppDbContext dbContext,
    IEmailService emailService,
    ILogger<WeeklySummaryJob> logger)
{
    public async Task ExecuteAsync()
    {
        var now = DateTime.UtcNow;
        var weekAgo = now.AddDays(-7);
        var overdueBefore = SiteTime.OverdueBefore();

        var activeProjects = await dbContext.Projects
            .AsNoTracking()
            .Where(p => p.Status == ProjectStatus.Active && p.Manager != null && p.Manager.IsActive)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Code,
                ManagerName = p.Manager!.FullName,
                ManagerEmail = p.Manager!.Email,
                TasksDoneThisWeek = p.Tasks.Count(t => t.Status == TaskStatus.Done && t.CompletedAt >= weekAgo),
                OverdueTasks = p.Tasks.Count(t => t.Status != TaskStatus.Done && t.DueDate < overdueBefore),
                NewSnagsThisWeek = p.Snags.Count(s => s.CreatedAt >= weekAgo),
                OpenSnags = p.Snags.Count(s => s.Status != SnagStatus.Closed)
            })
            .ToListAsync();

        if (activeProjects.Count == 0)
        {
            logger.LogInformation("WeeklySummaryJob: No Active projects found.");
            return;
        }

        foreach (var project in activeProjects)
        {
            try
            {
                var htmlBody =
                    $"<p>Hi {WebUtility.HtmlEncode(project.ManagerName)},</p>" +
                    $"<p>Here is the weekly summary for <strong>{WebUtility.HtmlEncode(project.Name)}</strong> ({WebUtility.HtmlEncode(project.Code)}):</p>" +
                    "<ul>" +
                    $"<li><strong>Tasks completed this week:</strong> {project.TasksDoneThisWeek}</li>" +
                    $"<li><strong>Overdue tasks:</strong> {project.OverdueTasks}</li>" +
                    $"<li><strong>New snags this week:</strong> {project.NewSnagsThisWeek}</li>" +
                    $"<li><strong>Total open snags:</strong> {project.OpenSnags}</li>" +
                    "</ul>" +
                    "<p>Log in to SiteTrack to view full project details.</p>";

                await emailService.SendEmailAsync(
                    project.ManagerEmail,
                    $"SiteTrack Weekly Summary: {project.Name} ({project.Code})",
                    htmlBody);
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Error))
                {
                    logger.LogError(ex, "WeeklySummaryJob: Failed to send summary email for project {ProjectId} to {Email}",
                        project.Id, project.ManagerEmail);
                }
            }
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("WeeklySummaryJob: Sent weekly summaries for {Count} active projects.", activeProjects.Count);
        }
    }
}
