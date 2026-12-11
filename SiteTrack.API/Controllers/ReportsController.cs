using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;

namespace SiteTrack.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReportsController(IReportExportService reportExportService) : ControllerBase
    {
        // GET /api/reports/projects/{projectId}/pdf (FR-28: Admin or owning ProjectManager)
        /// <summary>Exports a 6-section project progress report as PDF (Admin or owning Project Manager).</summary>
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet("projects/{projectId:int}/pdf")]
        public async Task<IActionResult> ExportProjectPdf(int projectId)
        {
            var (userId, role) = GetUserContext();
            var result = await reportExportService.ExportProjectPdfAsync(projectId, userId, role);
            return File(result.Content, result.ContentType, result.FileName);
        }

        // GET /api/reports/projects/{projectId}/excel (FR-28: Admin or owning ProjectManager)
        /// <summary>Exports a 6-section project progress report as Excel .xlsx (Admin or owning Project Manager).</summary>
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpGet("projects/{projectId:int}/excel")]
        public async Task<IActionResult> ExportProjectExcel(int projectId)
        {
            var (userId, role) = GetUserContext();
            var result = await reportExportService.ExportProjectExcelAsync(projectId, userId, role);
            return File(result.Content, result.ContentType, result.FileName);
        }

        private (int UserId, string Role) GetUserContext()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedException("Invalid user token.");

            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            return (userId, role);
        }
    }
}
