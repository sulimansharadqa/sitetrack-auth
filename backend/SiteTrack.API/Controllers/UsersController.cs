
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using sitetrack_02.API.Controllers;

namespace SiteTrack.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : BaseController
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>Creates a new staff account.</summary>
        /// <remarks>
        /// Allowed roles: **Admin** only. Email must be unique (`409 Conflict` if duplicate).
        ///
        /// Seeded `roleId` values: `1` = `Admin`, `2` = `Project Manager`, `3` = `Site Engineer`.
        /// </remarks>
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<UserResponseDto>> CreateUser(
            [FromBody] CreateUserRequestDto dto)
        {
            var result = await _userService.CreateUserAsync(dto, GetCurrentUserId());

            return CreatedAtAction(
                nameof(GetUserById),
                new { id = result.Id },
                result
            );
        }

        /// <summary>Lists all staff accounts.</summary>
        /// <remarks>Allowed roles: **Admin** only.</remarks>
        [ProducesResponseType(typeof(List<UserResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<List<UserResponseDto>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();

            return Ok(users);
        }


        /// <summary>Gets the authenticated user's own profile.</summary>
        /// <remarks>Allowed roles: Any authenticated user.</remarks>
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<UserResponseDto>> GetMyProfile()
        {
            var user = await _userService.GetUserByIdAsync(GetCurrentUserId());

            if (user == null)
            {
                throw new NotFoundException("User not found.");
            }

            return Ok(user);
        }


        /// <summary>Gets a single user by ID.</summary>
        /// <remarks>Allowed roles: **Admin** only.</remarks>
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin")]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserResponseDto>> GetUserById(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);

            if (user == null)
            {
                throw new NotFoundException("User not found.");
            }

            return Ok(user);
        }

        /// <summary>Searches users by full name or email.</summary>
        /// <remarks>Allowed roles: **Admin** only.</remarks>
        [ProducesResponseType(typeof(List<UserResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [Authorize(Roles = "Admin")]
        [HttpGet("search")]
        public async Task<ActionResult<List<UserResponseDto>>> SearchUsers(
            [FromQuery] string searchTerm)
        {
            var users = await _userService.SearchUsersAsync(searchTerm);

            return Ok(users);
        }


        /// <summary>Finds active users for member and manager pickers.</summary>
        /// <remarks>
        /// Allowed roles: Admin and Project Manager.
        /// Optional search (name or email) and role filter.
        /// Returns at most 50 active users.
        /// </remarks>
        [ProducesResponseType(typeof(List<UserLookupDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [Authorize(Roles = "Admin,Project Manager,ProjectManager")]
        [HttpGet("lookup")]
        public async Task<ActionResult<List<UserLookupDto>>> LookupUsers(
            [FromQuery] string? search,
            [FromQuery] string? role)
        {
            var users = await _userService.LookupAsync(search, role);

            return Ok(users);
        }











        /// <summary>Updates the authenticated user's own profile.</summary>
        /// <remarks>Allowed roles: **Any authenticated user** (derives user ID from JWT).</remarks>
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [Authorize]
        [HttpPut("me/profile")]
        public async Task<ActionResult<UserResponseDto>> UpdateMyProfile(
            [FromBody] UpdateUserRequestDto dto)
        {
            var userId = GetCurrentUserId();

            var updatedUser = await _userService.UpdateMyProfileAsync(
                userId,
                dto);

            if (updatedUser == null)
            {
                throw new NotFoundException("User not found.");
            }

            return Ok(updatedUser);
        }

        // Allows only Admins to change a user's role.
        /// <summary>Changes a user's system role.</summary>
        /// <remarks>
        /// Allowed roles: **Admin** only. Records an audit log entry.
        ///
        /// Seeded `roleId` values: `1` = `Admin`, `2` = `Project Manager`, `3` = `Site Engineer`.
        /// </remarks>
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}/role")]
        public async Task<ActionResult<UserResponseDto>> ChangeUserRole(
            int id,
            [FromBody] ChangeUserRoleRequestDto dto)
        {
            // Call the service to change the user's role.
            var updatedUser = await _userService.ChangeUserRoleAsync( id, dto.RoleId, GetCurrentUserId());

            // Return 404 if the user does not exist.
            if (updatedUser == null)
            {
                throw new NotFoundException("User not found.");
            }

            // Return the updated user.
            return Ok(updatedUser);
        }



        // Allows only Admins to activate or deactivate a user.
        /// <summary>Activates or deactivates a user account.</summary>
        /// <remarks>Allowed roles: **Admin** only. Deactivated users cannot log in.</remarks>
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}/status")]
        public async Task<IActionResult> SetUserActiveStatus(
            int id,
            [FromBody] UpdateUserStatusRequestDto dto)
        {
            var performedByUserId = GetCurrentUserId();

            var result = await _userService.SetUserActiveStatusAsync(
                id,
                dto.IsActive,
                performedByUserId);
            if (!result)
            {
                throw new NotFoundException("User not found.");
            }

            return Ok(new
            {
                message = dto.IsActive
                    ? "User account activated successfully."
                    : "User account deactivated successfully."
            });
        }

        /// <summary>Uploads or replaces the authenticated user's profile photo (&lt;= 2 MB).</summary>
        /// <remarks>Allowed formats: `.jpg`, `.jpeg`, `.png`, `.webp`.</remarks>
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize]
        [HttpPost("me/profile/photo")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<UserResponseDto>> UploadProfilePhoto(
            IFormFile photo)
        {
            // Get the authenticated user's ID from the JWT.
            var userId = GetCurrentUserId();

            // Check whether a photo was uploaded.
            if (photo == null || photo.Length == 0)
            {
                throw new BadRequestException("Please select an image.");
            }

            // Upload the photo through the user service.
            await using var stream = photo.OpenReadStream();

            var updatedUser = await _userService.UploadProfilePhotoAsync(
                userId,
                stream,
                photo.FileName,
                photo.Length);

            // Return 404 if the user does not exist.
            if (updatedUser == null)
            {
                throw new NotFoundException("User not found.");
            }

            return Ok(updatedUser);
        }


        // Changes the authenticated user's password.
        /// <summary>Changes the authenticated user's password after verifying current password.</summary>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize]
        [HttpPut("me/change-password")]
        public async Task<IActionResult> ChangeMyPassword(
            [FromBody] ChangePasswordRequestDto dto)
        {
            // Get the authenticated user's ID from the JWT token.
            var userId = GetCurrentUserId();
            var result = await _userService.ChangeMyPasswordAsync(userId, dto);

            if (!result)
            {
                throw new NotFoundException("User not found.");
            }
            return NoContent();
        }
    }
}