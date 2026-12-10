
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.Exceptions;

namespace sitetrack_02.API.Controllers
{
    public abstract class BaseController : ControllerBase
    {
        protected int GetCurrentUserId()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                throw new UnauthorizedException(
                    "User ID is missing or invalid in authentication token.");
            }

            return userId;
        }

        protected string GetCurrentUserRole()
        {
            return User.FindFirstValue(ClaimTypes.Role)
                ?? string.Empty;
        }
    }
}
