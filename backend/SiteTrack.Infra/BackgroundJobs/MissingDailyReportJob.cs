using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SiteTrack.Core.Common;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Data;
using System.Net;

namespace SiteTrack.Infra.BackgroundJobs;

/// <summary>
/// FR-24: Daily recurring job (6:00 PM) that reminds Site Engineers on Active projects
/// who have not submitted today's daily report.
/// </summary>
public sealed class MissingDailyReportJob(
    AppDbContext dbContext,
    INotificationService notificationService,
    IEmailService emailService,
    ILogger<MissingDailyReportJob> logger)
{
    public async Task ExecuteAsync()
    {
        var today = SiteTime.Today();

        var engineerMemberships = await dbContext.ProjectMembers
            .AsNoTracking()
            .Where(pm => pm.Project.Status == ProjectStatus.Active
                      && pm.User.IsActive
                      && (pm.User.Role.Name == "Site Engineer" || pm.User.Role.Name == "SiteEngineer"))
            .Select(pm => new
            {
                pm.ProjectId,
                ProjectName = pm.Project.Name,
                pm.UserId,
                UserName = pm.User.FullName,
                UserEmail = pm.User.Email
            })
            .ToListAsync();

        if (engineerMemberships.Count == 0)
        {
            logger.LogInformation("MissingDailyReportJob: No active Site Engineer memberships found.");
            return;
        }

        var submittedToday = await dbContext.DailyReports
            .AsNoTracking()
            .Where(dr => dr.ReportDate == today)
            .Select(dr => new { dr.ProjectId, dr.AuthorId })
            .ToListAsync();

        var submittedSet = submittedToday
            .Select(x => (x.ProjectId, x.AuthorId))
            .ToHashSet();

        var missing = engineerMemberships
            .Where(m => !submittedSet.Contains((m.ProjectId, m.UserId)))
            .ToList();

        foreach (var item in missing)
        {
            var title = "Missing Daily Report Reminder";
            var message = $"Please submit today's daily site report for {item.ProjectName} ({today:yyyy-MM-dd}).";

            try
            {
                await notificationService.CreateAsync(
                    item.UserId,
                    title,
                    message,
                    $"/projects/{item.ProjectId}/daily-reports");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "MissingDailyReportJob: Failed to create notification for user {UserId}", item.UserId);
            }

            try
            {
                var htmlBody =
                    $"<p>Hi {WebUtility.HtmlEncode(item.UserName)},</p>" +
                    $"<p>You have not submitted today's daily site report for <strong>{WebUtility.HtmlEncode(item.ProjectName)}</strong> ({today:yyyy-MM-dd}).</p>" +
                    "<p>Please submit your report in SiteTrack as soon as possible.</p>";

                await emailService.SendEmailAsync(
                    item.UserEmail,
                    $"SiteTrack: Missing Daily Report - {item.ProjectName}",
                    htmlBody);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "MissingDailyReportJob: Failed to send email to {Email}", item.UserEmail);
            }
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "MissingDailyReportJob: Sent {Count} missing daily report reminders for {Date}.",
                missing.Count,
                today);
        }
    }
}
