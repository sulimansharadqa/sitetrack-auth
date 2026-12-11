using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;
using sitetrack_02.API.Controllers;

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
    } }