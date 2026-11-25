
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;

namespace sitetrack_02.API.Controllers
{
    [Route("api")]
    [ApiController]
    [Authorize]
    public class TaskCommentsController(
        ITaskCommentService taskCommentService) : ControllerBase
    {
        // 1. GET /api/tasks/{taskId:int}/comments
        // Gets comments for a specific task.
        [HttpGet("tasks/{taskId:int}/comments")]
        public async Task<ActionResult<List<TaskCommentResponseDto>>>
            GetCommentsForTask(int taskId)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var comments = await taskCommentService.GetByTaskIdAsync(
                taskId,
                currentUserId,
                currentUserRole);

            return Ok(comments);
        }

        // 2. POST /api/tasks/{taskId:int}/comments
        // Creates a new comment for a task.
        [HttpPost("tasks/{taskId:int}/comments")]
        public async Task<ActionResult<TaskCommentResponseDto>>
            CreateComment(
                int taskId,
                [FromBody] CreateTaskCommentDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var createdComment = await taskCommentService.CreateAsync(
                taskId,
                dto,
                currentUserId,
                currentUserRole);

            return CreatedAtAction(
                nameof(GetCommentsForTask),
                new { taskId },
                createdComment);
        }

        // 3. PATCH /api/comments/{commentId:int}
        // Updates the text of an existing comment.
        [HttpPatch("comments/{commentId:int}")]
        public async Task<ActionResult> UpdateComment(
            int commentId,
            [FromBody] UpdateTaskCommentTextDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            await taskCommentService.UpdateTextAsync(
                commentId,
                dto,
                currentUserId,
                currentUserRole);

            return NoContent();
        }

        // 4. DELETE /api/comments/{commentId:int}
        // Deletes an existing comment.
        [HttpDelete("comments/{commentId:int}")]
        public async Task<ActionResult> DeleteComment(int commentId)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            await taskCommentService.DeleteAsync(
                commentId,
                currentUserId,
                currentUserRole);

            return NoContent();
        }

        // 5. GET /api/admin/task-comments
        // Gets paginated comments for the Admin dashboard.
        [Authorize(Roles = "Admin")]
        [HttpGet("admin/task-comments")]
        public async Task<ActionResult<PageResult<AdminTaskCommentResponseDto>>>
            GetAdminComments(
                [FromQuery] TaskCommentQueryParameters parameters)
        {
            var currentUserRole = GetCurrentUserRole();

            var comments = await taskCommentService.GetCommentsAsync(
                parameters,
                currentUserRole);

            return Ok(comments);
        }

        // =================== Helper Methods =====================

        private int GetCurrentUserId()
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                throw new UnauthorizedException(
                    "User ID is missing or invalid in authentication token.");
            }

            return userId;
        }

        private string GetCurrentUserRole()
        {
            return User.FindFirstValue(ClaimTypes.Role)
                ?? string.Empty;
        }
    }
}
