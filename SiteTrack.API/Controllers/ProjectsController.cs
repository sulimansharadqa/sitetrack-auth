using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using System.Security.Claims;

namespace sitetrack_02.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // All endpoints require authentication by default
    public class ProjectsController(IProjectService projectService) : ControllerBase
    {
        // 1. GET /api/projects (All authenticated roles, scoped per role, paginated)
        // Admin sees all, Project Manager sees own + member, Site Engineer sees member projects only
        [HttpGet]
        public async Task<ActionResult<PageResult<ProjectListItemDto>>> GetPage(
            [FromQuery] ProjectQueryParameters parameters)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var result = await projectService.GetPageAsync(parameters, currentUserId, currentUserRole);
            return Ok(result);
        }

        // 2. GET /api/projects/{id:int} (Member or Admin only, returns 403 for non-members)
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProjectDetailDto>> GetById(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var project = await projectService.GetByIdAsync(id, currentUserId, currentUserRole);
            return Ok(project);
        }

        // 3. POST /api/projects ([Authorize(Roles = "Admin,Project Manager,ProjectManager")])
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost]
        public async Task<ActionResult<ProjectDetailDto>> Create(
            [FromBody] CreateProjectDto dto)
        {
            var currentUserId = GetCurrentUserId();

            var createdProject = await projectService.CreateAsync(dto, currentUserId);
            return CreatedAtAction(nameof(GetById), new { id = createdProject.Id }, createdProject);
        }

        // 4. PUT /api/projects/{id:int} ([Authorize(Roles = "Admin,Project Manager,ProjectManager")])
        // Project Manager can only edit own projects; Admin can edit all
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult> Update(int id, [FromBody] UpdateProjectDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            await projectService.UpdateAsync(id, dto, currentUserId, currentUserRole);
            return NoContent();
        }

        // 5. PATCH /api/projects/{id:int}/status (Change status between Planning, Active, OnHold, Completed)
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPatch("{id:int}/status")]
        public async Task<ActionResult> ChangeStatus(int id, [FromBody] ChangeProjectStatusDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            await projectService.ChangeStatusAsync(id, dto.Status, currentUserId, currentUserRole);
            return NoContent();
        }

        // 6. POST /api/projects/upload-cover (Upload cover photo <= 2 MB)
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost("upload-cover")]
        public async Task<ActionResult> UploadCoverPhoto(IFormFile file)
        {
            if (file is null || file.Length == 0)
            {
                throw new InvalidFileException("A valid image file must be provided.");
            }
            await using var stream = file.OpenReadStream();
            var coverPhotoUrl = await projectService.UploadCoverPhotoAsync(stream, file.FileName, file.Length);
            return Ok(new { coverPhotoUrl });
        }

        // 7. DELETE /api/projects/{id:int} (Admin only)
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            var currentUserRole = GetCurrentUserRole();
            await projectService.DeleteAsync(id, currentUserRole);
            return NoContent();
        }

        

        // =================== Helper Method =====================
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
