using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Service;
using sitetrack_02.API.Controllers;
using System.Security.Claims;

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

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<UserResponseDto>> CreateUser(
            [FromBody] CreateUserRequestDto dto)
        {
            var result = await _userService.CreateUserAsync(dto);

            return CreatedAtAction(
                nameof(GetUserById),
                new { id = result.Id },
                result
            );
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
                throw new NotFoundException("User not found.");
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
                throw new NotFoundException("User not found.");
            }

            // Return the updated user.
            return Ok(updatedUser);
        }


        // Allows only Admins to activate or deactivate a user.
        // Allows only Admins to activate or deactivate a user.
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