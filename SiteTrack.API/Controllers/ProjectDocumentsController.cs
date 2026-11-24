using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;

namespace sitetrack_02.API.Controllers
{
    [Route("api/projects/{projectId:int}/documents")]
    [ApiController]
    [Authorize] // All project members and Admin (scoped per project in service)
    public class ProjectDocumentsController(IDocumentService documentService) : ControllerBase
    {
        // 1. GET /api/projects/{projectId:int}/documents (All project members & Admin)
        [HttpGet]
        public async Task<ActionResult<List<DocumentResponseDto>>> GetDocuments(int projectId)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var documents = await documentService.GetByProjectAsync(projectId, currentUserId, currentUserRole);
            return Ok(documents);
        }

        // 2. POST /api/projects/{projectId:int}/documents (All project members & Admin)
        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<DocumentResponseDto>> UploadDocument(
            int projectId,
            [FromForm] UploadDocumentDto dto)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var result = await documentService.UploadAsync(projectId, dto, currentUserId, currentUserRole);
            return CreatedAtAction(nameof(GetDocuments), new { projectId }, result);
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