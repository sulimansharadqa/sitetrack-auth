using SiteTrack.Core.DTOs;
using System.Threading.Tasks;

namespace SiteTrack.Core.Service
{
    public interface INotificationService
    {
        // FR-22: Creates an in-app notification in DB (IsRead = false)
        Task<NotificationResponseDto> CreateAsync(
            int userId,
            string title,
            string message,
            string? link = null);

        // FR-22: Returns user notifications list + UnreadCount for navbar bell
        Task<UserNotificationsResponseDto> GetUserNotificationsAsync(int userId);

        // FR-22: Returns unread notification count for navbar badge counter
        Task<int> GetUnreadCountAsync(int userId);

        // FR-22: Marks a single notification as read (enforces user ownership)
        Task MarkAsReadAsync(int notificationId, int userId);

        // FR-22: Marks all unread notifications for the user as read
        Task MarkAllAsReadAsync(int userId);
    }
}
