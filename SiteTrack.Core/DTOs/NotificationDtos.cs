using System;
using System.Collections.Generic;

namespace SiteTrack.Core.DTOs
{
    // Single notification item returned to the client
    public record NotificationResponseDto(
        int Id,
        int UserId,
        string Title,
        string Message,
        string? Link,
        bool IsRead,
        DateTime CreatedAt
    );

    // FR-22: User notifications list + UnreadCount for navbar bell
    public record UserNotificationsResponseDto(
        List<NotificationResponseDto> Notifications,
        int UnreadCount
    );
}
