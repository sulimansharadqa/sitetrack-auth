
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace SiteTrack.API.Controllers
{
    [Route("api")]
    [ApiController]
    [Authorize]
    public class TaskCommentsController(
        ITaskCommentService taskCommentService) : BaseController
    {
        // 1. GET /api/tasks/{taskId:int}/comments
        // Gets comments for a specific task.
        /// <summary>Gets task comments in chronological order.</summary>
        [ProducesResponseType(typeof(List<TaskCommentResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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
        /// <summary>Posts a new comment on a task.</summary>
        [ProducesResponseType(typeof(TaskCommentResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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
        /// <summary>Edits the caller's own comment.</summary>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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
        /// <summary>Deletes a comment (author or Admin).</summary>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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
        /// <summary>Gets paginated task comments across all projects (Admin only).</summary>
        [ProducesResponseType(typeof(PageResult<AdminTaskCommentResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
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

    }
}
