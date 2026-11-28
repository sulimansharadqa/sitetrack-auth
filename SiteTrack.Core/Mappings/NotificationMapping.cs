using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Mappings
{
    public static class NotificationMapping
    {
        // Maps Notification entity -> NotificationResponseDto
        public static NotificationResponseDto ToResponseDto(this Notification notification)
        {
            return new NotificationResponseDto(
                Id: notification.Id,
                UserId: notification.UserId,
                Title: notification.Title,
                Message: notification.Message,
                Link: notification.Link,
                IsRead: notification.IsRead,
                CreatedAt: notification.CreatedAt
            );
        }
    }
}
