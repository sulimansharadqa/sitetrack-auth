using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;

namespace SiteTrack.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // Allows users to log in without an existing JWT token
        /// <summary>Authenticates a user with email and password and returns a JWT token.</summary>
        /// <remarks>Public endpoint (`[AllowAnonymous]`). Rejects deactivated accounts (`IsActive = false`) with `401 Unauthorized`.</remarks>
        [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login(
            [FromBody] LoginRequestDto dto)
        {
            var result = await _authService.LoginAsync(dto);

            return Ok(result);
        }

        /// <summary>Creates a new Site Engineer account.</summary>
        /// <remarks>Public endpoint (`[AllowAnonymous]`). The role is fixed on the server.</remarks>
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto dto)
        {
            await _authService.RegisterAsync(dto);

            return StatusCode(StatusCodes.Status201Created);
        }

        /// <summary>Emails a password reset link.</summary>
        /// <remarks>Public endpoint (`[AllowAnonymous]`). Returns `204` whether or not the email is registered.</remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto dto)
        {
            await _authService.ForgotPasswordAsync(dto);

            return NoContent();
        }

        /// <summary>Sets a new password with the token from the reset email.</summary>
        /// <remarks>Public endpoint (`[AllowAnonymous]`). The token works once and expires after 15 minutes.</remarks>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto dto)
        {
            await _authService.ResetPasswordAsync(dto);

            return NoContent();
        }
    }
}