
using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;

namespace SiteTrack.Infra.Repository
{
    public class TaskCommentRepository(AppDbContext context)
        : ITaskCommentRepository
    {
        public async Task<PageResult<TaskComment>> GetCommentsAsync(
            TaskCommentQueryParameters parameters,
            int currentUserId,
            string currentUserRole)
        {
            var query = context.TaskComments
                .AsNoTracking()
                .Include(c => c.Author)
                .Include(c => c.Task)
                .ThenInclude(t => t.Project)
                .AsQueryable();

            // Apply role-based project access.
            
            if (string.Equals(currentUserRole, "Project Manager",
                StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(c =>
                    c.Task!.Project!.ManagerId == currentUserId);
            }
            else if (string.Equals(currentUserRole, "Site Engineer",
                StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(c =>
                    c.Task!.Project!.Members.Any(m =>
                        m.UserId == currentUserId));
            }
            else if (!string.Equals(currentUserRole, "Admin",
                StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(c => false);
            }

            // Filter by project.
            if (parameters.ProjectId.HasValue)
            {
                query = query.Where(c =>
                    c.Task!.ProjectId == parameters.ProjectId.Value);
            }

            // Filter by task.
            if (parameters.TaskId.HasValue)
            {
                query = query.Where(c =>
                    c.TaskId == parameters.TaskId.Value);
            }

            // Filter by comment author.
            if (parameters.AuthorId.HasValue)
            {
                query = query.Where(c =>
                    c.AuthorId == parameters.AuthorId.Value);
            }

            // Search within comment content.
            if (!string.IsNullOrWhiteSpace(parameters.Search))
            {
                var search = $"%{parameters.Search.Trim()}%";

                query = query.Where(c =>
                    EF.Functions.ILike(c.Text, search));
            }

            // Calculate total count before pagination.
            var totalCount = await query.CountAsync();

            // Normalize pagination values.
            var page = parameters.Page < 1 ? 1 : parameters.Page;

            var pageSize = parameters.PageSize < 1
                ? 10
                : Math.Min(parameters.PageSize, 50);

            var comments = await query
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PageResult<TaskComment>(
                comments,
                page,
                pageSize,
                totalCount);
        }

        public async Task<TaskComment?> GetByIdAsync(int commentId)
        {
            return await context.TaskComments
                .Include(c => c.Task)
                    .ThenInclude(t => t.Project)
                .Include(c => c.Author)
                .FirstOrDefaultAsync(c => c.Id == commentId);
        }

        public async Task<TaskComment> CreateAsync(TaskComment comment)
        {
            context.TaskComments.Add(comment);
            await context.SaveChangesAsync();

            await context.Entry(comment)
                .Reference(c => c.Author)
                .LoadAsync();

            return comment;
        }

        public async Task UpdateAsync(TaskComment comment)
        {
            await context.SaveChangesAsync();
        }

        public async Task DeleteAsync(TaskComment comment)
        {
            context.TaskComments.Remove(comment);
            await context.SaveChangesAsync();
        }
    }
}
