using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.Dtos.RoleDtos;
using SiteTrack.Core.Dtos.UserDtos;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Services;
using SiteTrack.Infra.Service;
using System.Security.Claims;

namespace SiteTrack.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<UserResponseDto>> CreateUser(
            [FromBody] CreateUserRequestDto dto)
        {
            try
            {
                var result = await _userService.CreateUserAsync(dto);

              
                return CreatedAtAction(
                    nameof(GetUserById),
                    new { id = result.Id },
                    result
                );
            }
            catch (ValidationException ex)
            {
                return BadRequest(new
                {
                    errors = ex.Errors.Select(e => new
                    {
                        field = e.PropertyName,
                        message = e.ErrorMessage
                    })
                });
            }
            catch (DuplicateEmailException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }


        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<List<UserResponseDto>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();

            return Ok(users);
        }


        [Authorize(Roles = "Admin")]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserResponseDto>> GetUserById(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            return Ok(user);
        }


        [Authorize(Roles = "Admin")]
        [HttpGet("search")]
        public async Task<ActionResult<List<UserResponseDto>>> SearchUsers(
    [FromQuery] string searchTerm)
        {
            var users = await _userService.SearchUsersAsync(searchTerm);

            return Ok(users);
        }





        [Authorize]
        [HttpPut("me/profile")]
        public async Task<ActionResult<UserResponseDto>> UpdateMyProfile(
    [FromBody] UpdateUserRequestDto dto)
        {
            try
            {
                var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(userIdValue, out var userId))
                {
                    return Unauthorized();
                }

                var updatedUser = await _userService.UpdateMyProfileAsync(userId, dto);

                if (updatedUser == null)
                {
                    return NotFound(new { message = "User not found." });
                }

                return Ok(updatedUser);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new
                {
                    errors = ex.Errors.Select(e => new
                    {
                        field = e.PropertyName,
                        message = e.ErrorMessage
                    })
                });
            }
            catch (DuplicateEmailException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        // Allows only Admins to change a user's role.
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}/role")]
        public async Task<ActionResult<UserResponseDto>> ChangeUserRole(
            int id,
            [FromBody] ChangeUserRoleRequestDto dto)
        {
            // Call the service to change the user's role.
            var updatedUser = await _userService.ChangeUserRoleAsync(
                id,
                dto.RoleId);

            // Return 404 if the user does not exist.
            if (updatedUser == null)
            {
                return NotFound(new { message = "User not found." });
            }

            // Return the updated user.
            return Ok(updatedUser);
        }


        // Allows only Admins to activate or deactivate a user.
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}/status")]
        public async Task<IActionResult> SetUserActiveStatus(
            int id,
            [FromBody] UpdateUserStatusRequestDto dto)
        {
            // Update the user's active status through the service.
            var result = await _userService.SetUserActiveStatusAsync(
                id,
                dto.IsActive);

            // Return 404 if the user does not exist.
            if (!result)
            {
                return NotFound(new { message = "User not found." });
            }

            // Return success message.
            return Ok(new
            {
                message = dto.IsActive
                    ? "User account activated successfully."
                    : "User account deactivated successfully."
            });
        }



        [Authorize]
        [HttpPost("me/profile/photo")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<UserResponseDto>> UploadProfilePhoto(
            IFormFile photo)
        {
            // Get the authenticated user's ID from the JWT.
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized();
            }

            // Check whether a photo was uploaded.
            if (photo == null || photo.Length == 0)
            {
                return BadRequest(new
                {
                    message = "Please select an image."
                });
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
                return NotFound(new { message = "User not found." });
            }

            return Ok(updatedUser);
        }


        // Changes the authenticated user's password.
        [Authorize]
        [HttpPut("me/change-password")]
        public async Task<IActionResult> ChangeMyPassword(
            [FromBody] ChangePasswordRequestDto dto)
        {
            // Get the authenticated user's ID from the JWT token.
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
                return Unauthorized();

            var result = await _userService.ChangeMyPasswordAsync(userId, dto);

            if (!result)
                return NotFound(new { message = "User not found." });

            return NoContent();
        }


    }
}