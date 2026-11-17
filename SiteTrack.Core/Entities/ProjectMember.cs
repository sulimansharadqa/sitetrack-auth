using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Entities
{
    public class ProjectMember
    {
        public int ProjectId { get; set; }

        public int UserId { get; set; }

        public string ProjectRole { get; set; } = string.Empty;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public Project Project { get; set; } = null!;

        public User User { get; set; } = null!;
    }
}
