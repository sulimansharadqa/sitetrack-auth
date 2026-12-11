using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace SiteTrack.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TasksController(ITaskService taskService) : BaseController
    {
        // 1. GET /api/projects/{projectId:int}/tasks (Member or Admin; supports filters)
        /// <summary>Lists project tasks with optional filters (`assigneeId`, `phase`, `status`, `overdueOnly`).</summary>
        /// <remarks>Allowed: project members or Admin (`403` for non-members).</remarks>
        [ProducesResponseType(typeof(List<TaskResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet("/api/projects/{projectId:int}/tasks")]
        public async Task<ActionResult<List<TaskResponseDto>>> GetProjectTasks(
            int projectId,
            [FromQuery] TaskFilterDto filters)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            var tasks = await taskService.GetByProjectAsync(projectId, filters, currentUserId, currentUserRole);
            return Ok(tasks);
        }

        // 2. POST /api/projects/{projectId:int}/tasks ([Authorize(Roles = "Admin,Project Manager,ProjectManager")])
        /// <summary>Creates a new task in `ToDo` status and notifies the assignee.</summary>
        /// <remarks>
        /// Allowed roles: **Admin** or owning **Project Manager**. Assignee must be an active project member.
        ///
        /// Accepted `priority` values: `Low`, `Medium`, `High`, `Critical`.
        /// </remarks>
        [ProducesResponseType(typeof(TaskResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost("/api/projects/{projectId:int}/tasks")]
        public async Task<ActionResult<TaskResponseDto>> CreateTask(
            int projectId,
            [FromBody] CreateTaskDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            var created = await taskService.CreateAsync(projectId, dto, currentUserId, currentUserRole);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // 3. GET /api/tasks/{id:int} (Task details view)
        /// <summary>Gets full task details including `IsOverdue` and `CommentsCount`.</summary>
        [ProducesResponseType(typeof(TaskResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TaskResponseDto>> GetById(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            var task = await taskService.GetByIdAsync(id, currentUserId, currentUserRole);
            return Ok(task);
        }

        // 4. PUT /api/tasks/{id:int} ([Authorize(Roles = "Admin,Project Manager,ProjectManager")] — also supports Gantt date drag)
        /// <summary>Updates task details (`Status` cannot be edited directly).</summary>
        /// <remarks>
        /// Allowed roles: **Admin** or owning **Project Manager**. Rejected if task is `Done` or project is `Completed`.
        ///
        /// Accepted `priority` values: `Low`, `Medium`, `High`, `Critical`.
        /// </remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult> UpdateTask(
            int id,
            [FromBody] UpdateTaskDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            await taskService.UpdateAsync(id, dto, currentUserId, currentUserRole);
            return NoContent();
        }

        // 5. GET /api/tasks/my (Sorted by DueDate ascending)
        /// <summary>Gets all tasks assigned to the authenticated user across all projects, sorted by `DueDate` ascending.</summary>
        [ProducesResponseType(typeof(List<TaskResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [HttpGet("my")]
        public async Task<ActionResult<List<TaskResponseDto>>> GetMyTasks()
        {
            var currentUserId = GetCurrentUserId();
            var tasks = await taskService.GetMyTasksAsync(currentUserId);
            return Ok(tasks);
        }

        // 6. POST /api/tasks/{id:int}/transition (lifecycle actions: Start, SendForReview, Approve, Return, Block, Unblock)
        /// <summary>Transitions a task through the Table 5.1 lifecycle workflow.</summary>
        /// <remarks>
        /// Actions: **Start** (`ToDo -> InProgress`, Assignee), **SendForReview** (`InProgress -> InReview`, Assignee),
        /// **Approve** (`InReview -> Done`, PM/Admin), **Return** (`InReview -> InProgress`, PM/Admin, Reason required),
        /// **Block** (`ToDo`/`InProgress -> Blocked`, Assignee/PM/Admin, Reason required), **Unblock** (`Blocked -> InProgress`, PM/Admin).
        /// </remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpPost("{id:int}/transition")]
        public async Task<ActionResult> TransitionTask(
            int id,
            [FromBody] TaskTransitionRequestDto transition)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            await taskService.TransitionAsync(id, transition, currentUserId, currentUserRole);
            return NoContent();
        }

        // Convenience action endpoints  (alias routes for UI convenience)
        [HttpPost("{id:int}/start")]
        public async Task<ActionResult> StartTask(int id) =>
            await TransitionTask(id, new TaskTransitionRequestDto("Start", null));

        [HttpPost("{id:int}/review")]
        public async Task<ActionResult> SubmitForReview(int id) =>
            await TransitionTask(id, new TaskTransitionRequestDto("SendForReview", null));

        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost("{id:int}/approve")]
        public async Task<ActionResult> ApproveTask(int id) =>
            await TransitionTask(id, new TaskTransitionRequestDto("Approve", null));

        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost("{id:int}/return")]
        public async Task<ActionResult> ReturnTask(int id, [FromBody] string reason) =>
            await TransitionTask(id, new TaskTransitionRequestDto("Return", reason));

        [HttpPost("{id:int}/block")]
        public async Task<ActionResult> BlockTask(int id, [FromBody] string reason) =>
            await TransitionTask(id, new TaskTransitionRequestDto("Block", reason));

        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost("{id:int}/unblock")]
        public async Task<ActionResult> UnblockTask(int id) =>
            await TransitionTask(id, new TaskTransitionRequestDto("Unblock", null));

        // 7. DELETE /api/tasks/{id:int} (PM or Admin only)
        /// <summary>Deletes a non-Done task.</summary>
        /// <remarks>Allowed roles: **Admin** or owning **Project Manager**.</remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeleteTask(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            await taskService.DeleteAsync(id, currentUserId, currentUserRole);
            return NoContent();
        }

    }
}
