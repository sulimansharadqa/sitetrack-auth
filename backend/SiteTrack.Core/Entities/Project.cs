using SiteTrack.Core.Enums;

namespace SiteTrack.Core.Entities
{
    public class Project
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime PlannedEndDate { get; set; }
        public decimal Budget { get; set; }
        public string? CoverPhotoUrl { get; set; }
        public ProjectStatus Status { get; set; } = ProjectStatus.Planning;

        // Foreign Key: Project Manager
        public int ManagerId { get; set; }
        public User? Manager { get; set; }


        // Navigation Properties
        public List<ProjectMember> Members { get; set; } = [];
        public List<ProjectTask> Tasks { get; set; } = [];
        public List<DailyReport> DailyReports { get; set; } = [];
        public List<Snag> Snags { get; set; } = [];
        public List<ProjectDocument> Documents { get; set; } = [];

    }
}
