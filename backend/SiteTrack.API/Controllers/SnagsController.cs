using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;


namespace SiteTrack.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SnagsController(ISnagService snagService) : BaseController
    {
        // 1. GET /api/projects/{projectId:int}/snags (All project members & Admin)
        /// <summary>Lists project snags with optional status, severity, and assignedToId filters.</summary>
        [ProducesResponseType(typeof(List<SnagResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet("/api/projects/{projectId:int}/snags")]
        public async Task<ActionResult<List<SnagResponseDto>>> GetProjectSnags(
            int projectId,
            [FromQuery] SnagFilterDto filters)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var snags = await snagService.GetByProjectAsync(projectId, filters, currentUserId, currentUserRole);
            return Ok(snags);
        }

        // GET /api/snags/my (any signed-in user; returns only their own assigned snags)
        /// <summary>Gets the snags assigned to the authenticated user across all projects, sorted by due date.</summary>
        [ProducesResponseType(typeof(List<SnagResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [HttpGet("my")]
        public async Task<ActionResult<List<SnagResponseDto>>> GetMySnags()
        {
            var snags = await snagService.GetMyAsync(GetCurrentUserId());
            return Ok(snags);
        }

        // 2. POST /api/projects/{projectId:int}/snags (Any project member & Admin — FR-18)
        /// <summary>Logs a new snag in Open status with a required photo (&lt;= 2 MB).</summary>
        [ProducesResponseType(typeof(SnagResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpPost("/api/projects/{projectId:int}/snags")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<SnagResponseDto>> CreateSnag(
            int projectId,
            [FromForm] CreateSnagDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var created = await snagService.CreateAsync(projectId, dto, currentUserId, currentUserRole);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // 3. GET /api/snags/{id:int} (Project members & Admin)
        /// <summary>Gets snag details by ID.</summary>
        [ProducesResponseType(typeof(SnagResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<SnagResponseDto>> GetById(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var snag = await snagService.GetByIdAsync(id, currentUserId, currentUserRole);
            return Ok(snag);
        }

        // 4. POST /api/snags/{id:int}/assign ([Authorize(Roles = "Admin,Project Manager,ProjectManager")] — FR-19)
        /// <summary>Assigns an Open snag to a project member with a due date and notifies them (PM/Admin).</summary>
        [ProducesResponseType(typeof(SnagResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost("{id:int}/assign")]
        public async Task<ActionResult<SnagResponseDto>> AssignSnag(
            int id,
            [FromBody] AssignSnagDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var updated = await snagService.AssignAsync(id, dto, currentUserId, currentUserRole);
            return Ok(updated);
        }

        // 5. POST /api/snags/{id:int}/mark-fixed (Assignee or Admin — multipart/form-data with AfterPhoto — FR-19)
        /// <summary>Marks an Assigned snag as Fixed with a required after-photo (&lt;= 2 MB) (Assignee/Admin).</summary>
        [ProducesResponseType(typeof(SnagResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpPost("{id:int}/mark-fixed")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<SnagResponseDto>> MarkFixed(
            int id,
            [FromForm] MarkSnagFixedDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var updated = await snagService.MarkFixedAsync(id, dto, currentUserId, currentUserRole);
            return Ok(updated);
        }

        // 6. POST /api/snags/{id:int}/verify ([Authorize(Roles = "Admin,Project Manager,ProjectManager")] — FR-20)
        /// <summary>Verifies and permanently closes a Fixed snag (PM/Admin).</summary>
        [ProducesResponseType(typeof(SnagResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost("{id:int}/verify")]
        public async Task<ActionResult<SnagResponseDto>> VerifySnag(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var updated = await snagService.VerifyAsync(id, currentUserId, currentUserRole);
            return Ok(updated);
        }

        // 7. POST /api/snags/{id:int}/reopen ([Authorize(Roles = "Admin,Project Manager,ProjectManager")] — FR-20)
        /// <summary>Reopens a Fixed snag back to Assigned with a required reason and notifies assignee (PM/Admin).</summary>
        [ProducesResponseType(typeof(SnagResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpPost("{id:int}/reopen")]
        public async Task<ActionResult<SnagResponseDto>> ReopenSnag(
            int id,
            [FromBody] ReopenSnagDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var updated = await snagService.ReopenAsync(id, dto, currentUserId, currentUserRole);
            return Ok(updated);
        }
    }
}