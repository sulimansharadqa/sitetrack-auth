using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace SiteTrack.API.Controllers
{
    [ApiController]
    [Route("api/projects/{projectId}/members")]
    [Authorize]
    public class ProjectMembersController : BaseController
    {
        private readonly IProjectMemberService _projectMemberService;

        public ProjectMembersController(
            IProjectMemberService projectMemberService)
        {
            _projectMemberService = projectMemberService;
        }

        // Adds a member to a project.
        /// <summary>Adds an active user to a project.</summary>
        /// <remarks>Allowed roles: **Admin** or owning **Project Manager**. Rejected if project is `Completed`.</remarks>
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [HttpPost]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        public async Task<IActionResult> AddMember(
            int projectId,
            [FromBody] AddProjectMemberRequestDto dto)
        {
            // Get the authenticated user's ID from the JWT token.
            var requesterId = GetCurrentUserId();

            await _projectMemberService.AddMemberAsync(
                projectId,
                dto.UserId,
                dto.ProjectRole,
                requesterId);

            return Created(
                $"/api/projects/{projectId}/members",
                new { message = "Member added successfully." });
        }

        // Removes a member from a project.
        /// <summary>Removes a member from a project.</summary>
        /// <remarks>Allowed roles: **Admin** or owning **Project Manager**. Project manager cannot remove themselves.</remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpDelete("{userId}")]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        public async Task<IActionResult> RemoveMember(
            int projectId,
            int userId)
        {
            // Get the authenticated user's ID from the JWT token.
            var requesterId = GetCurrentUserId();

            // Remove the project member.
            await _projectMemberService.RemoveMemberAsync(
                projectId,
                userId,
                requesterId);

            return NoContent();
        }

        // Gets all members of a project.
        /// <summary>Lists all members of a project.</summary>
        /// <remarks>Allowed: project members, owning Project Manager, or Admin (`403` for non-members).</remarks>
        [ProducesResponseType(typeof(List<ProjectMemberResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet]
        public async Task<IActionResult> GetProjectMembers(int projectId)
        {
            // Get the authenticated user's ID from the JWT token.
            var requesterId = GetCurrentUserId();

            // Get all project members.
            var members = await _projectMemberService.GetProjectMembersAsync(
                projectId,
                requesterId);

            return Ok(members);
        }
    }
}