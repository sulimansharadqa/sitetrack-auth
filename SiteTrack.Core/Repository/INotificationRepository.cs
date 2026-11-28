using SiteTrack.Core.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SiteTrack.Core.Repository
{
    public interface INotificationRepository
    {
        // Persists a newly created notification
        Task<Notification> CreateAsync(Notification notification);

        // Retrieves all notifications for a user ordered newest first
        Task<List<Notification>> GetByUserIdAsync(int userId);

        // Returns the count of unread notifications for a user
        Task<int> GetUnreadCountAsync(int userId);

        // Single notification lookup by ID
        Task<Notification?> GetByIdAsync(int notificationId);

        // Updates an existing notification entity
        Task UpdateAsync(Notification notification);

        // Marks all unread notifications for a user as read and returns the number of updated rows
        Task<int> MarkAllAsReadAsync(int userId);
    }
}
