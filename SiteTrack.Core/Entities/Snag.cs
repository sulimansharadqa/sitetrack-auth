using SiteTrack.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Entities
{
    public class Snag
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public SnagSeverity Severity { get; set; } = SnagSeverity.Minor;
        public SnagStatus Status { get; set; } = SnagStatus.Open;
        public DateTime? DueDate { get; set; }
        public string PhotoUrl { get; set; } = string.Empty;
        public string? AfterPhotoUrl { get; set; }
        public string? ReopenReason { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ClosedAt { get; set; }

        
        public int ProjectId { get; set; }
        public Project? Project { get; set; }

        public int ReportedById { get; set; }
        public User? ReportedBy { get; set; }

        public int? AssignedToId { get; set; }
        public User? AssignedTo { get; set; }
    }
}
