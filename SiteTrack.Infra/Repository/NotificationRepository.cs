using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SiteTrack.Infra.Repository
{
    public class NotificationRepository(AppDbContext db) : INotificationRepository
    {
        public async Task<Notification> CreateAsync(Notification notification)
        {
            db.Notifications.Add(notification);
            await db.SaveChangesAsync();
            return notification;
        }

        public async Task<List<Notification>> GetByUserIdAsync(int userId)
        {
            return await db.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .ToListAsync();
        }

        public async Task<int> GetUnreadCountAsync(int userId)
        {
            return await db.Notifications
                .AsNoTracking()
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        public async Task<Notification?> GetByIdAsync(int notificationId)
        {
            return await db.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId);
        }

        public async Task UpdateAsync(Notification notification)
        {
            await db.SaveChangesAsync();
        }

        public async Task<int> MarkAllAsReadAsync(int userId)
        {
            return await db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
        }
    }
}
