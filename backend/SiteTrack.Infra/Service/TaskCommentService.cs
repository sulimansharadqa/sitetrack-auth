using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;

namespace SiteTrack.Infra.Service
{
    public class TaskCommentService(
        ITaskCommentRepository commentRepository,
        ITaskRepository taskRepository,
        IProjectService projectService,
        IValidator<CreateTaskCommentDto> createValidator,
        IValidator<UpdateTaskCommentTextDto> updateValidator,
        IAuditService auditService) : ITaskCommentService

    {
        // Gets comments for a specific task.
        public async Task<List<TaskCommentResponseDto>> GetByTaskIdAsync(
            int taskId,
            int currentUserId,
            string currentUserRole)
        {
            var task = await taskRepository.GetByIdAsync(taskId)
                ?? throw new NotFoundException(
                    $"Task with ID {taskId} was not found.");

            await projectService.EnsureMemberOrAdminAsync(
                task.ProjectId,
                currentUserId,
                currentUserRole);

            var comments = await commentRepository.GetByTaskIdAsync(taskId);

            return comments
                .Select(c => c.ToResponseDto())
                .ToList();
        }

        // Gets paginated comments for the Admin dashboard.
        public async Task<PageResult<AdminTaskCommentResponseDto>> GetCommentsAsync(
            TaskCommentQueryParameters parameters,
            string currentUserRole)
        {
            if (!string.Equals(
                currentUserRole,
                "Admin",
                StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenException(
                    "Only administrators can view all task comments.");
            }

            var result = await commentRepository.GetCommentsAsync(parameters);

            var items = result.Items
                .Select(c => c.ToAdminResponseDto())
                .ToList();

            return new PageResult<AdminTaskCommentResponseDto>(
                items,
                result.Page,
                result.PageSize,
                result.TotalCount);
        }

        // Creates a comment for a task.
        public async Task<TaskCommentResponseDto> CreateAsync(
            int taskId,
            CreateTaskCommentDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await createValidator.ValidateAndThrowAsync(dto);

            var task = await taskRepository.GetByIdAsync(taskId)
                ?? throw new NotFoundException(
                    $"Task with ID {taskId} was not found.");

            await projectService.EnsureMemberOrAdminAsync(
                task.ProjectId,
                currentUserId,
                currentUserRole);

            await projectService.EnsureProjectNotCompletedAsync(
                task.ProjectId);

            var comment = dto.ToEntity(taskId, currentUserId);

            var createdComment =
                await commentRepository.CreateAsync(comment);

            return createdComment.ToResponseDto();
        }

        // Updates the text of an existing comment.
        public async Task UpdateTextAsync(
            int commentId,
            UpdateTaskCommentTextDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await updateValidator.ValidateAndThrowAsync(dto);

            var comment = await commentRepository.GetByIdAsync(commentId)
                ?? throw new NotFoundException(
                    $"Comment with ID {commentId} was not found.");

            var task = comment.Task
                ?? throw new NotFoundException(
                    $"Task for comment with ID {commentId} was not found.");

            await projectService.EnsureMemberOrAdminAsync(
                task.ProjectId,
                currentUserId,
                currentUserRole);

            if (comment.AuthorId != currentUserId)
            {
                throw new ForbiddenException(
                    "You can only edit your own comments.");
            }

            await projectService.EnsureProjectNotCompletedAsync(
                task.ProjectId);

            comment.UpdateFromDto(dto);

            await commentRepository.UpdateAsync(comment);
        }

        // Deletes an existing comment.
        public async Task DeleteAsync(
            int commentId,
            int currentUserId,
            string currentUserRole)
        {
            var comment = await commentRepository.GetByIdAsync(commentId)
                ?? throw new NotFoundException(
                    $"Comment with ID {commentId} was not found.");

            var task = comment.Task
                ?? throw new NotFoundException(
                    $"Task for comment with ID {commentId} was not found.");

            await projectService.EnsureMemberOrAdminAsync(
                task.ProjectId,
                currentUserId,
                currentUserRole);

            var isAdmin = string.Equals(
                currentUserRole,
                "Admin",
                StringComparison.OrdinalIgnoreCase);

            if (!isAdmin && comment.AuthorId != currentUserId)
            {
                throw new ForbiddenException(
                    "You can only delete your own comments.");
            }

            await projectService.EnsureProjectNotCompletedAsync(
                task.ProjectId);

            var isModeration = comment.AuthorId != currentUserId;
            var authorName = comment.Author?.FullName;

            await commentRepository.DeleteAsync(comment);

            // Only removing someone else's comment is audited.
            if (isModeration)
            {
                await auditService.LogAsync(
                    currentUserId,
                    "Comment Deleted",
                    "Task",
                    task.Id,
                    $"Comment by '{authorName}' on task '{task.Title}' was deleted.");
            }
        }
    }
}
