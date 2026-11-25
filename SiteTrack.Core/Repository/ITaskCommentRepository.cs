
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Repository
{
    public interface ITaskCommentRepository
    {
        // Gets all comments for a specific task in chronological order.
        Task<List<TaskComment>> GetByTaskIdAsync(int taskId);

        // Gets paginated comments with optional filters.
        Task<PageResult<TaskComment>> GetCommentsAsync(
            TaskCommentQueryParameters parameters);

        // Gets a single comment with its task, project, and author.
        Task<TaskComment?> GetByIdAsync(int commentId);

        // Creates a new task comment.
        Task<TaskComment> CreateAsync(TaskComment comment);

        // Updates an existing task comment.
        Task UpdateAsync(TaskComment comment);

        // Deletes an existing task comment.
        Task DeleteAsync(TaskComment comment);


    }
}
