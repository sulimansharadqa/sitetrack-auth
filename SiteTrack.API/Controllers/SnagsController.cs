using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace sitetrack_02.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SnagsController(ISnagService snagService) : ControllerBase
    {
        // 1. GET /api/projects/{projectId:int}/snags (All project members & Admin)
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

        // 2. POST /api/projects/{projectId:int}/snags (Any project member & Admin — FR-18)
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
        [HttpGet("{id:int}")]
        public async Task<ActionResult<SnagResponseDto>> GetById(int id)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var snag = await snagService.GetByIdAsync(id, currentUserId, currentUserRole);
            return Ok(snag);
        }

        // 4. POST /api/snags/{id:int}/assign ([Authorize(Roles = "Admin,Project Manager,ProjectManager")] — FR-19)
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

        // =================== Helper Methods =====================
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
