using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;
using System.Threading.Tasks;

namespace sitetrack_02.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReportsController(IReportExportService reportExportService) : ControllerBase
    {
        // GET /api/reports/projects/{projectId}/pdf (FR-28: Admin or owning ProjectManager)
        [HttpGet("projects/{projectId:int}/pdf")]
        public async Task<IActionResult> ExportProjectPdf(int projectId)
        {
            var (userId, role) = GetUserContext();
            var result = await reportExportService.ExportProjectPdfAsync(projectId, userId, role);
            return File(result.Content, result.ContentType, result.FileName);
        }

        // GET /api/reports/projects/{projectId}/excel (FR-28: Admin or owning ProjectManager)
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
