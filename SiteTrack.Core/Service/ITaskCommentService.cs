
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Service
{
    public interface ITaskCommentService
    {
        // Gets comments for a specific task.
        Task<List<TaskCommentResponseDto>> GetByTaskIdAsync(
            int taskId,
            int currentUserId,
            string currentUserRole);

        // Gets paginated comments for the Admin dashboard.
        Task<PageResult<AdminTaskCommentResponseDto>> GetCommentsAsync(
            TaskCommentQueryParameters parameters,
            string currentUserRole);

        // Creates a comment for a task.
        Task<TaskCommentResponseDto> CreateAsync(
            int taskId,
            CreateTaskCommentDto dto,
            int currentUserId,
            string currentUserRole);

        // Updates the text of an existing comment.
        Task UpdateTextAsync(
            int commentId,
            UpdateTaskCommentTextDto dto,
            int currentUserId,
            string currentUserRole);

        // Deletes an existing comment.
        Task DeleteAsync(
            int commentId,
            int currentUserId,
            string currentUserRole);
    }
}
