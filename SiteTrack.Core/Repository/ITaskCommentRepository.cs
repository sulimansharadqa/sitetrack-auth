
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Repository
{
    public interface ITaskCommentRepository
    {
        // Gets paginated comments using filters and role-based access.
        Task<PageResult<TaskComment>> GetCommentsAsync(
            TaskCommentQueryParameters parameters,
            int currentUserId,
            string currentUserRole);

        // Gets a single comment with its task and author.
        Task<TaskComment?> GetByIdAsync(int commentId);

        // Creates a new task comment.
        Task<TaskComment> CreateAsync(TaskComment comment);

        // Updates an existing task comment.
        Task UpdateAsync(TaskComment comment);

        // Deletes an existing task comment.
        Task DeleteAsync(TaskComment comment);
    }
}
