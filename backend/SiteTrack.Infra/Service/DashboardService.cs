using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.Common;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Data;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Infra.Service
{
    public class DashboardService(AppDbContext context) : IDashboardService
    {
        public async Task<DashboardKpisDto> GetKpisAsync(int userId, string role)
        {
            //var now = DateTime.UtcNow;
            var (projectsQuery, tasksQuery, snagsQuery) = GetScopedQueries(userId, role);

            var activeProjectsCount = await projectsQuery
                .CountAsync(p => p.Status == ProjectStatus.Active);

            var overdueTasksCount = await tasksQuery
                .CountAsync(t => t.DueDate < SiteTime.OverdueBefore() && t.Status != TaskStatus.Done);

            var openSnagsCount = await snagsQuery
                .CountAsync(s => s.Status != SnagStatus.Closed);

            var isSiteEngineer = !string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
                              && !string.Equals(role, "ProjectManager", StringComparison.OrdinalIgnoreCase)
                              && !string.Equals(role, "Project Manager", StringComparison.OrdinalIgnoreCase);

            var activeProjectProgresses = await projectsQuery
                .Where(p => p.Status == ProjectStatus.Active)
                .Select(p => new
                {
                    TotalTasks = isSiteEngineer
                        ? p.Tasks.Count(t => t.AssigneeId == userId)
                        : p.Tasks.Count,
                    DoneTasks = isSiteEngineer
                        ? p.Tasks.Count(t => t.AssigneeId == userId && t.Status == TaskStatus.Done)
                        : p.Tasks.Count(t => t.Status == TaskStatus.Done)
                })
                .ToListAsync();

            double averageProgressPercent = 0;
            if (activeProjectProgresses.Count > 0)
            {
                averageProgressPercent = Math.Round(
                    activeProjectProgresses.Average(p =>
                        p.TotalTasks == 0 ? 0.0 : (double)p.DoneTasks / p.TotalTasks * 100.0),
                    2);
            }

            return new DashboardKpisDto(
                activeProjectsCount,
                overdueTasksCount,
                openSnagsCount,
                averageProgressPercent
            );
        }

        public async Task<DashboardChartsDto> GetChartsAsync(int userId, string role)
        {
            var (_, tasksQuery, snagsQuery) = GetScopedQueries(userId, role);

            // 1. Weekly Task Velocity (last 8 weeks, Monday-aligned UTC buckets, 0-filled)
            var todayUtc = DateTime.UtcNow.Date;
            var daysSinceMonday = ((int)todayUtc.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var currentWeekStart = DateTime.SpecifyKind(todayUtc.AddDays(-daysSinceMonday), DateTimeKind.Utc);
            var eightWeeksStart = currentWeekStart.AddDays(-7 * 7);

            var completedDates = await tasksQuery
                .Where(t => t.Status == TaskStatus.Done
                         && t.CompletedAt != null
                         && t.CompletedAt >= eightWeeksStart)
                .Select(t => t.CompletedAt!.Value)
                .ToListAsync();

            var countsByWeek = new Dictionary<DateTime, int>();
            foreach (var completedAt in completedDates)
            {
                var date = completedAt.Date;
                var offset = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
                var weekStart = DateTime.SpecifyKind(date.AddDays(-offset), DateTimeKind.Utc);
                countsByWeek[weekStart] = countsByWeek.GetValueOrDefault(weekStart) + 1;
            }

            var weeklyVelocity = new List<WeeklyTaskVelocityPointDto>(8);
            for (var i = 0; i < 8; i++)
            {
                var weekStart = eightWeeksStart.AddDays(i * 7);
                weeklyVelocity.Add(new WeeklyTaskVelocityPointDto(
                    weekStart,
                    weekStart.ToString("MMM dd"),
                    countsByWeek.GetValueOrDefault(weekStart)
                ));
            }

            // 2. Open Snags by Severity per Project (Status != Closed)
            var severityRows = await snagsQuery
                .Where(s => s.Status != SnagStatus.Closed && s.Project != null)
                .GroupBy(s => new { s.ProjectId, ProjectName = s.Project!.Name, s.Severity })
                .Select(g => new { g.Key.ProjectId, g.Key.ProjectName, g.Key.Severity, Count = g.Count() })
                .ToListAsync();

            var openSnagsBySeverity = severityRows
                .GroupBy(r => new { r.ProjectId, r.ProjectName })
                .Select(g => new ProjectSnagsBySeverityDto(
                    g.Key.ProjectId,
                    g.Key.ProjectName,
                    g.Where(r => r.Severity == SnagSeverity.Minor).Sum(r => r.Count),
                    g.Where(r => r.Severity == SnagSeverity.Major).Sum(r => r.Count),
                    g.Where(r => r.Severity == SnagSeverity.Critical).Sum(r => r.Count)))
                .OrderBy(p => p.ProjectName)
                .ToList();

            return new DashboardChartsDto(weeklyVelocity, openSnagsBySeverity);
        }

        private (
            IQueryable<SiteTrack.Core.Entities.Project> Projects,
            IQueryable<SiteTrack.Core.Entities.ProjectTask> Tasks,
            IQueryable<SiteTrack.Core.Entities.Snag> Snags
        ) GetScopedQueries(int userId, string role)
        {
            var isAdmin = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
            var isManager = string.Equals(role, "ProjectManager", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(role, "Project Manager", StringComparison.OrdinalIgnoreCase);

            var projectsQuery = context.Projects.AsNoTracking();
            var tasksQuery = context.Tasks.AsNoTracking();
            var snagsQuery = context.Snags.AsNoTracking();

            if (!isAdmin)
            {
                if (isManager)
                {
                    projectsQuery = projectsQuery.Where(p => p.ManagerId == userId);
                    tasksQuery = tasksQuery.Where(t => t.Project != null && t.Project.ManagerId == userId);
                    snagsQuery = snagsQuery.Where(s => s.Project != null && s.Project.ManagerId == userId);
                }
                else
                {
                    projectsQuery = projectsQuery.Where(p => p.Members.Any(m => m.UserId == userId));
                    tasksQuery = tasksQuery.Where(t => t.AssigneeId == userId);
                    snagsQuery = snagsQuery.Where(s => s.AssignedToId == userId || s.ReportedById == userId);
                }
            }

            return (projectsQuery, tasksQuery, snagsQuery);
        }
    }
}
