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
        // Gets comments for a specific task in chronological order.
        public async Task<List<TaskComment>> GetByTaskIdAsync(int taskId)
        {
            return await context.TaskComments
                .AsNoTracking()
                .Include(c => c.Author)
                    .ThenInclude(a => a!.Role)
                .Where(c => c.TaskId == taskId)
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .ToListAsync();
        }

        // Gets paginated comments with optional filters.
        public async Task<PageResult<TaskComment>> GetCommentsAsync(
            TaskCommentQueryParameters parameters)
        {
            var query = context.TaskComments
                .AsNoTracking()
                .Include(c => c.Author)
                    .ThenInclude(a => a!.Role)
                .Include(c => c.Task)
                    .ThenInclude(t => t!.Project)
                .AsQueryable();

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
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PageResult<TaskComment>(
                comments,
                page,
                pageSize,
                totalCount);
        }

        // Gets a single comment with its task, project, and author.
        public async Task<TaskComment?> GetByIdAsync(int commentId)
        {
            return await context.TaskComments
                .Include(c => c.Author)
                    .ThenInclude(a => a!.Role)
                .Include(c => c.Task)
                    .ThenInclude(t => t!.Project)
                .FirstOrDefaultAsync(c => c.Id == commentId);
        }

        // Creates a new task comment.
        public async Task<TaskComment> CreateAsync(TaskComment comment)
        {
            context.TaskComments.Add(comment);

            await context.SaveChangesAsync();

            // Load the author for response mapping.
            await context.Entry(comment)
                .Reference(c => c.Author)
                .LoadAsync();

            await context.Entry(comment.Author!)
                .Reference(a => a.Role)
                .LoadAsync();

            return comment;
        }

        // Updates an existing task comment.
        public async Task UpdateAsync(TaskComment comment)
        {
            await context.SaveChangesAsync();
        }

        // Deletes an existing task comment.
        public async Task DeleteAsync(TaskComment comment)
        {
            context.TaskComments.Remove(comment);

            await context.SaveChangesAsync();
        }


    }
}
