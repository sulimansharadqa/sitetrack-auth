using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace SiteTrack.API.Controllers
{
    [Route("api/projects/{projectId:int}/documents")]
    [ApiController]
    [Authorize] // All project members and Admin (scoped per project in service)
    public class ProjectDocumentsController(IDocumentService documentService) : BaseController
    {
        // 1. GET /api/projects/{projectId:int}/documents (All project members & Admin)
        /// <summary>Lists all project documents and their versions.</summary>
        [ProducesResponseType(typeof(List<DocumentResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet]
        public async Task<ActionResult<List<DocumentResponseDto>>> GetDocuments(int projectId)
        {
            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            var documents = await documentService.GetByProjectAsync(projectId, currentUserId, currentUserRole);
            return Ok(documents);
        }

        // 2. POST /api/projects/{projectId:int}/documents (All project members & Admin)
        /// <summary>Uploads a PDF or image document (&lt;= 2 MB) with automatic Version + 1 versioning.</summary>
        [ProducesResponseType(typeof(DocumentResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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

    }
}