using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Data;
using System;
using System.Linq;
using System.Threading.Tasks;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Infra.Service
{
    public class DashboardService(AppDbContext context) : IDashboardService
    {
        public async Task<DashboardKpisDto> GetKpisAsync(int userId, string role)
        {
            var now = DateTime.UtcNow;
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

            var activeProjectsCount = await projectsQuery
                .CountAsync(p => p.Status == ProjectStatus.Active);

            var overdueTasksCount = await tasksQuery
                .CountAsync(t => t.DueDate < now && t.Status != TaskStatus.Done);

            var openSnagsCount = await snagsQuery
                .CountAsync(s => s.Status != SnagStatus.Closed);

            var activeProjectProgresses = await projectsQuery
                .Where(p => p.Status == ProjectStatus.Active)
                .Select(p => new
                {
                    TotalTasks = p.Tasks.Count,
                    DoneTasks = p.Tasks.Count(t => t.Status == TaskStatus.Done)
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
    }
}
