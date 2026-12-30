using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SiteTrack.Core.Common;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Data;
using System.Net;
using System.Text;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Infra.BackgroundJobs;

/// <summary>
/// FR-24: Daily recurring job (morning) that sends one consolidated email and in-app notification
/// per assignee for overdue tasks on Active projects.
/// </summary>
public sealed class OverdueTasksJob(
    AppDbContext dbContext,
    INotificationService notificationService,
    IEmailService emailService,
    ILogger<OverdueTasksJob> logger)
{
    public async Task ExecuteAsync()
    {
        var overdueBefore = SiteTime.OverdueBefore();

        var overdueTasks = await dbContext.Tasks
            .AsNoTracking()
            .Where(t => t.Project != null
                     && t.Project.Status == ProjectStatus.Active
                     && t.Status != TaskStatus.Done
                     && t.DueDate < overdueBefore
                     && t.Assignee != null
                     && t.Assignee.IsActive)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.DueDate,
                ProjectName = t.Project!.Name,
                t.AssigneeId,
                AssigneeName = t.Assignee!.FullName,
                AssigneeEmail = t.Assignee!.Email
            })
            .ToListAsync();

        if (overdueTasks.Count == 0)
        {
            logger.LogInformation("OverdueTasksJob: No overdue tasks found on Active projects.");
            return;
        }

        var groupedByAssignee = overdueTasks.GroupBy(t => new
        {
            t.AssigneeId,
            t.AssigneeName,
            t.AssigneeEmail
        });

        foreach (var group in groupedByAssignee)
        {
            var count = group.Count();
            var taskWord = count == 1 ? "task" : "tasks";
            var title = $"Overdue Tasks Reminder ({count})";
            var message = $"You have {count} overdue {taskWord} across active projects: " +
                          string.Join(", ", group.Select(t => $"\"{t.Title}\" ({t.ProjectName})"));

            try
            {
                await notificationService.CreateAsync(
                    group.Key.AssigneeId,
                    title,
                    message,
                    "/tasks/my");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "OverdueTasksJob: Failed to create in-app notification for user {UserId}", group.Key.AssigneeId);
            }

            try
            {
                var sb = new StringBuilder();
                sb.Append($"<p>Hi {WebUtility.HtmlEncode(group.Key.AssigneeName)},</p>");
                sb.Append($"<p>You have <strong>{count}</strong> overdue {taskWord} on active projects:</p><ul>");
                foreach (var task in group)
                {
                    sb.Append($"<li><strong>{WebUtility.HtmlEncode(task.Title)}</strong> — {WebUtility.HtmlEncode(task.ProjectName)} (Due: {task.DueDate:yyyy-MM-dd})</li>");
                }
                sb.Append("</ul><p>Please review and update your tasks in SiteTrack.</p>");

                await emailService.SendEmailAsync(
                    group.Key.AssigneeEmail,
                    $"SiteTrack: {count} Overdue {taskWord} Reminder",
                    sb.ToString());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "OverdueTasksJob: Failed to send email to {Email}", group.Key.AssigneeEmail);
            }
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "OverdueTasksJob: Processed {TaskCount} overdue tasks for {AssigneeCount} assignees.",
                overdueTasks.Count,
                groupedByAssignee.Count());
        }
    }
}
