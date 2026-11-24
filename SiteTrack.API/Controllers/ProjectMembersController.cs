using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Services;
using System.Security.Claims;

namespace SiteTrack.API.Controllers
{
    [ApiController]
    [Route("api/projects/{projectId}/members")]
    [Authorize]
    public class ProjectMembersController : ControllerBase
    {
        private readonly IProjectMemberService _projectMemberService;

        public ProjectMembersController(
            IProjectMemberService projectMemberService)
        {
            _projectMemberService = projectMemberService;
        }



        // Adds a member to a project.
        [HttpPost]
        [Authorize(Roles = "Admin,Project Manager")]
        public async Task<IActionResult> AddMember(
            int projectId,
            [FromBody] AddProjectMemberRequestDto dto)
        {
            // Get the authenticated user's ID from the JWT token.
            var requesterIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(requesterIdValue, out var requesterId))
                return Unauthorized();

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
        [HttpDelete("{userId}")]
        [Authorize(Roles = "Admin,Project Manager")]
        public async Task<IActionResult> RemoveMember(
            int projectId,
            int userId)
        {
            // Get the authenticated user's ID from the JWT token.
            var requesterIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(requesterIdValue, out var requesterId))
                return Unauthorized();

            // Remove the project member.
            await _projectMemberService.RemoveMemberAsync(
                projectId,
                userId,
                requesterId);

            return NoContent();
        }

        // Gets all members of a project.
        [HttpGet]
        public async Task<IActionResult> GetProjectMembers(int projectId)
        {
            // Get the authenticated user's ID from the JWT token.
            var requesterIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(requesterIdValue, out var requesterId))
                return Unauthorized();

            // Get all project members.
            var members = await _projectMemberService.GetProjectMembersAsync(
                projectId,
                requesterId);

            return Ok(members);
        }
    } }