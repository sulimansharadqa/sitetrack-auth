using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;

namespace SiteTrack.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // All endpoints require authentication by default
    public class ProjectsController(IProjectService projectService) : BaseController
    {
        // 1. GET /api/projects (All authenticated roles, scoped per role, paginated)
        // Admin sees all, Project Manager sees own + member, Site Engineer sees member projects only
        /// <summary>Gets a paginated, filtered, and sorted list of projects scoped by caller role.</summary>
        /// <remarks>Admin: all projects; Project Manager: own/member projects; Site Engineer: member projects only.</remarks>
        [ProducesResponseType(typeof(PageResult<ProjectListItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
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
        /// <summary>Gets project details, members, progress %, latest 5 daily reports, and open snags.</summary>
        /// <remarks>Returns `403 Forbidden` if caller is not a member/manager of the project (unless Admin).</remarks>
        [ProducesResponseType(typeof(ProjectDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProjectDetailDto>> GetById(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var project = await projectService.GetByIdAsync(id, currentUserId, currentUserRole);
            return Ok(project);
        }

        // 3. POST /api/projects ([Authorize(Roles = "Admin,Project Manager,ProjectManager")])
        /// <summary>Creates a new project and adds the creator as Project Manager member.</summary>
        /// <remarks>Allowed roles: **Admin**, **Project Manager**. `Code` must be unique (`409`).</remarks>
        [ProducesResponseType(typeof(ProjectDetailDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost]
        public async Task<ActionResult<ProjectDetailDto>> Create(
            [FromBody] CreateProjectDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var createdProject = await projectService.CreateAsync(dto, currentUserId, currentUserRole);
            return CreatedAtAction(nameof(GetById), new { id = createdProject.Id }, createdProject);
        }

        // 4. PUT /api/projects/{id:int} ([Authorize(Roles = "Admin,Project Manager,ProjectManager")])
        // Project Manager can only edit own projects; Admin can edit all
        /// <summary>Updates project details.</summary>
        /// <remarks>
        /// Allowed roles: **Admin** or owning **Project Manager**. Rejected if project is `Completed` (`400`).
        ///
        /// </remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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
        /// <summary>Changes project status (`Planning`, `Active`, `OnHold`, `Completed`).</summary>
        /// <remarks>Allowed roles: **Admin** or owning **Project Manager**. Once `Completed`, project becomes read-only.</remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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
        /// <summary>Uploads a project cover photo (&lt;= 2 MB).</summary>
        /// <remarks>Allowed roles: **Admin**, **Project Manager**. Formats: `.jpg`, `.jpeg`, `.png`, `.webp`.</remarks>
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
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

        // 7. DELETE /api/projects/{id:int}/cover (Remove project cover photo)
        /// <summary>Removes a project's cover photo.</summary>
        /// <remarks>Allowed roles: **Admin** or owning **Project Manager**. Rejected if project is `Completed` (`400`).</remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpDelete("{id:int}/cover")]
        public async Task<ActionResult> DeleteCoverPhoto(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            await projectService.DeleteCoverPhotoAsync(id, currentUserId, currentUserRole);
            return NoContent();
        }

        // 8. DELETE /api/projects/{id:int} (Admin only)
        /// <summary>Deletes a non-completed project.</summary>
        /// <remarks>Allowed roles: **Admin** only.</remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            await projectService.DeleteAsync(id, currentUserId, currentUserRole);
            return NoContent();
        }

    }
}
