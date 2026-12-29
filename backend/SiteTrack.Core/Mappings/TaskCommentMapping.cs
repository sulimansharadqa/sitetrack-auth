using SiteTrack.Core.Common;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Core.Mappings
{
    public static class TaskCommentMapping
    {
        // Convert a create DTO into a TaskComment entity.
        public static TaskComment ToEntity(
            this CreateTaskCommentDto dto,
            int taskId,
            int authorId)
        {
            return new TaskComment
            {
                TaskId = taskId,
                AuthorId = authorId,
                Text = dto.Text.Trim(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = null
            };
        }

        // Update an existing comment from an update DTO.
        public static void UpdateFromDto(
            this TaskComment comment,
            UpdateTaskCommentTextDto dto)
        {
            comment.Text = dto.Text.Trim();
            comment.UpdatedAt = DateTime.UtcNow;
        }

        // Convert a TaskComment entity into a response DTO.
        public static TaskCommentResponseDto ToResponseDto(
            this TaskComment comment)
        {
            return new TaskCommentResponseDto(
                comment.Id,
                comment.TaskId,
                comment.AuthorId,
                comment.Author?.FullName ?? string.Empty,
                comment.Author?.PhotoUrl,
                comment.Text,
                comment.CreatedAt,
                comment.UpdatedAt,
                comment.Author?.Role?.Name
            );
        }

        // Convert a TaskComment entity into an Admin dashboard response DTO.
        public static AdminTaskCommentResponseDto ToAdminResponseDto(this TaskComment comment)
        {
            var task = comment.Task;

            return new AdminTaskCommentResponseDto(
                comment.Id,
                comment.TaskId,
                comment.Task?.Title ?? string.Empty,
                comment.Task?.ProjectId ?? 0,
                comment.Task?.Project?.Name ?? string.Empty,
                comment.AuthorId,
                comment.Author?.FullName ?? string.Empty,
                comment.Author?.PhotoUrl,
                comment.Text,
                comment.CreatedAt,
                comment.UpdatedAt,
                comment.Author?.Role?.Name,
                task?.Project?.Code ?? string.Empty,
                task?.Project?.Status,
                task?.Status,
                // Same overdue rule as TaskMapping.
                task != null && task.DueDate < SiteTime.OverdueBefore() && task.Status != TaskStatus.Done
            );
        }
    }
}
