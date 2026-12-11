
namespace SiteTrack.Core.Entities
{
    public class AuditLog
    {
        public int Id { get; set; }

        // User who performed the action
        public int UserId { get; set; }
        public User? User { get; set; }

        // Action details
        public string Action { get; set; } = string.Empty;
        public string EntityName { get; set; } = string.Empty;
        public int? EntityId { get; set; }
        public string? Details { get; set; }

        // When the action occurred
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
