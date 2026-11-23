using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;

namespace sitetrack_02.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TasksController(ITaskService taskService) : ControllerBase
    {
        // 1. GET /api/projects/{projectId:int}/tasks (Member or Admin; supports filters)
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
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TaskResponseDto>> GetById(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            var task = await taskService.GetByIdAsync(id, currentUserId, currentUserRole);
            return Ok(task);
        }

        // 4. PUT /api/tasks/{id:int} ([Authorize(Roles = "Admin,Project Manager,ProjectManager")] — also supports Gantt date drag)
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
        [HttpGet("my")]
        public async Task<ActionResult<List<TaskResponseDto>>> GetMyTasks()
        {
            var currentUserId = GetCurrentUserId();
            var tasks = await taskService.GetMyTasksAsync(currentUserId);
            return Ok(tasks);
        }

        // 6. POST /api/tasks/{id:int}/transition (lifecycle actions: Start, SendForReview, Approve, Return, Block, Unblock)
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
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeleteTask(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            await taskService.DeleteAsync(id, currentUserId, currentUserRole);
            return NoContent();
        }

        //===================== Helper Methods =====================
        private int GetCurrentUserId()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                throw new UnauthorizedException("User ID is missing or invalid in authentication token.");
            }
            return userId;
        }
        private string GetCurrentUserRole()
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        }
        
    }
}
