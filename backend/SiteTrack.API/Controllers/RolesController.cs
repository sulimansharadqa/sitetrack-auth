
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;

namespace SiteTrack.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RolesController(IUserService userService) : BaseController
    {
        /// <summary>Lists all system roles with their ids.</summary>
        /// <remarks>Allowed roles: Admin only.</remarks>
        [ProducesResponseType(typeof(List<RoleResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<List<RoleResponseDto>>> GetRoles()
        {
            return Ok(await userService.GetRolesAsync());
        }
    }
}
