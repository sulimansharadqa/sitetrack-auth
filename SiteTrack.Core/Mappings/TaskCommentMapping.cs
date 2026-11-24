
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;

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
                comment.UpdatedAt
            );
        }
    }
}
