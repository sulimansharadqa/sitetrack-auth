using Microsoft.Extensions.Logging;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SiteTrack.Infra.Service
{
    public class NotificationService(
        INotificationRepository notificationRepository,
        ILogger<NotificationService> logger) : INotificationService
    {
        public async Task<NotificationResponseDto> CreateAsync(
            int userId,
            string title,
            string message,
            string? link = null)
        {
            if (userId <= 0)
                throw new BadRequestException("UserId must be a positive integer.");

            if (string.IsNullOrWhiteSpace(title))
                throw new BadRequestException("Notification title is required.");

            if (string.IsNullOrWhiteSpace(message))
                throw new BadRequestException("Notification message is required.");

            var trimmedTitle = title.Trim();
            var trimmedMessage = message.Trim();
            var trimmedLink = string.IsNullOrWhiteSpace(link) ? null : link.Trim();

            if (trimmedTitle.Length > 200)
                trimmedTitle = trimmedTitle[..200];

            if (trimmedMessage.Length > 1000)
                trimmedMessage = trimmedMessage[..1000];

            if (trimmedLink != null && trimmedLink.Length > 500)
                trimmedLink = trimmedLink[..500];

            var notification = new Notification
            {
                UserId = userId,
                Title = trimmedTitle,
                Message = trimmedMessage,
                Link = trimmedLink,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            var created = await notificationRepository.CreateAsync(notification);

            logger.LogInformation(
                "Notification #{NotificationId} created for user #{UserId}: {Title}",
                created.Id, userId, created.Title);

            return created.ToResponseDto();
        }

        public async Task<UserNotificationsResponseDto> GetUserNotificationsAsync(int userId)
        {
            var notifications = await notificationRepository.GetByUserIdAsync(userId);
            var items = notifications.Select(n => n.ToResponseDto()).ToList();
            var unreadCount = items.Count(n => !n.IsRead);

            return new UserNotificationsResponseDto(items, unreadCount);
        }

        public async Task<int> GetUnreadCountAsync(int userId)
        {
            return await notificationRepository.GetUnreadCountAsync(userId);
        }

        public async Task MarkAsReadAsync(int notificationId, int userId)
        {
            var notification = await notificationRepository.GetByIdAsync(notificationId)
                ?? throw new NotFoundException($"Notification with ID {notificationId} was not found.");

            if (notification.UserId != userId)
                throw new ForbiddenException("You do not have permission to access this notification.");

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await notificationRepository.UpdateAsync(notification);
            }
        }

        public async Task MarkAllAsReadAsync(int userId)
        {
            var updatedCount = await notificationRepository.MarkAllAsReadAsync(userId);

            logger.LogInformation(
                "Marked {Count} notifications as read for user #{UserId}",
                updatedCount, userId);
        }
    }
}
