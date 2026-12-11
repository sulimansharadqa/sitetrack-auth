using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Service;


namespace SiteTrack.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class NotificationsController(INotificationService notificationService) : BaseController
    {
        // GET /api/notifications (Authenticated user notifications + UnreadCount — FR-22)
        /// <summary>Gets the authenticated user's notifications and unread count.</summary>
        [ProducesResponseType(typeof(UserNotificationsResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [HttpGet]
        public async Task<ActionResult<UserNotificationsResponseDto>> GetMyNotifications()
        {
            var currentUserId = GetCurrentUserId();
            var result = await notificationService.GetUserNotificationsAsync(currentUserId);
            return Ok(result);
        }

        // GET /api/notifications/unread-count (Navbar badge counter — FR-22)
        /// <summary>Gets the unread notification count for the navbar badge.</summary>
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [HttpGet("unread-count")]
        public async Task<ActionResult<object>> GetUnreadCount()
        {
            var currentUserId = GetCurrentUserId();
            var unreadCount = await notificationService.GetUnreadCountAsync(currentUserId);
            return Ok(new { unreadCount });
        }

        // PATCH /api/notifications/{id:int}/read (Mark single notification as read — FR-22)
        /// <summary>Marks a single notification belonging to the caller as read.</summary>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var currentUserId = GetCurrentUserId();
            await notificationService.MarkAsReadAsync(id, currentUserId);
            return NoContent();
        }

        // PATCH /api/notifications/read-all (Mark all user notifications as read — FR-22)
        /// <summary>Marks all notifications for the caller as read.</summary>
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var currentUserId = GetCurrentUserId();
            await notificationService.MarkAllAsReadAsync(currentUserId);
            return NoContent();
        }

       
    }
}
