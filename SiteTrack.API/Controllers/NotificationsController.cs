using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using System.Security.Claims;
using System.Threading.Tasks;

namespace sitetrack_02.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class NotificationsController(INotificationService notificationService) : ControllerBase
    {
        // GET /api/notifications (Authenticated user notifications + UnreadCount — FR-22)
        [HttpGet]
        public async Task<ActionResult<UserNotificationsResponseDto>> GetMyNotifications()
        {
            var currentUserId = GetCurrentUserId();
            var result = await notificationService.GetUserNotificationsAsync(currentUserId);
            return Ok(result);
        }

        // GET /api/notifications/unread-count (Navbar badge counter — FR-22)
        [HttpGet("unread-count")]
        public async Task<ActionResult<object>> GetUnreadCount()
        {
            var currentUserId = GetCurrentUserId();
            var unreadCount = await notificationService.GetUnreadCountAsync(currentUserId);
            return Ok(new { unreadCount });
        }

        // PATCH /api/notifications/{id:int}/read (Mark single notification as read — FR-22)
        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var currentUserId = GetCurrentUserId();
            await notificationService.MarkAsReadAsync(id, currentUserId);
            return NoContent();
        }

        // PATCH /api/notifications/read-all (Mark all user notifications as read — FR-22)
        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var currentUserId = GetCurrentUserId();
            await notificationService.MarkAllAsReadAsync(currentUserId);
            return NoContent();
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claim, out var userId))
                throw new UnauthorizedException("Invalid user identity claim.");

            return userId;
        }
    }
}
