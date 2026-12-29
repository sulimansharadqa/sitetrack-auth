using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.Common;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Infra.Repository
{
    public class TaskRepository(AppDbContext db) : ITaskRepository
    {
        // Project tasks with filters for List and Kanban boards
        public async Task<List<ProjectTask>> GetByProjectAsync(int projectId, TaskFilterDto filters)
        {
            var query = db.Tasks
                .AsNoTracking()
                .Include(t => t.Assignee)
                .Include(t => t.Project)
                .Include(t => t.Comments)
                .Where(t => t.ProjectId == projectId);

            if (filters.AssigneeId.HasValue)
                query = query.Where(t => t.AssigneeId == filters.AssigneeId.Value);

            if (!string.IsNullOrWhiteSpace(filters.Phase))
                query = query.Where(t => EF.Functions.ILike(t.Phase, filters.Phase.Trim()));

            if (filters.Status.HasValue)
                query = query.Where(t => t.Status == filters.Status.Value);

            if (filters.OverdueOnly == true)
            {
                var overdueBefore = SiteTime.OverdueBefore();
                query = query.Where(t => t.DueDate < overdueBefore && t.Status != TaskStatus.Done);
            }

            return await query
                .OrderBy(t => t.DueDate)
                .ThenBy(t => t.Id)
                .ToListAsync();
        }

        // Across all projects for the assigned engineer, sorted by DueDate ascending
        public async Task<List<ProjectTask>> GetMyTasksAsync(int engineerId)
        {
            return await db.Tasks
                .AsNoTracking()
                .Include(t => t.Assignee)
                .Include(t => t.Project)
                .Include(t => t.Comments)
                .Where(t => t.AssigneeId == engineerId
                    && t.Project!.Members.Any(m => m.UserId == engineerId))
                .OrderBy(t => t.DueDate)
                .ThenBy(t => t.Id)
                .ToListAsync();
        }

        public async Task<ProjectTask?> GetByIdAsync(int id)
        {
            return await db.Tasks
                .Include(t => t.Assignee)
                .Include(t => t.Project)
                .Include(t => t.Comments)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<ProjectTask> CreateAsync(ProjectTask task)
        {
            db.Tasks.Add(task);
            await db.SaveChangesAsync();
            await db.Entry(task).Reference(t => t.Assignee).LoadAsync();
            await db.Entry(task).Reference(t => t.Project).LoadAsync();
            return task;
        }

        public async Task UpdateAsync(ProjectTask task)
        {
            await db.SaveChangesAsync();
        }
        public async Task<bool> DeleteAsync(int id)
        {
            var task = await db.Tasks.FindAsync(id);
            if (task is null)
                return false;
            db.Tasks.Remove(task);
            await db.SaveChangesAsync();
            return true;
        }
    }
}
