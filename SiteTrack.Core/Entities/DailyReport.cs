
namespace SiteTrack.Core.Entities
{
    public class DailyReport
    {
        public int Id { get; set; }

        // Foreign Keys
        public int ProjectId { get; set; }
        public int AuthorId { get; set; }

        // Report Information
        public DateOnly ReportDate { get; set; }
        public string Weather { get; set; } = string.Empty;
        public int WorkersCount { get; set; }
        public string WorkDone { get; set; } = string.Empty;
        public string? Problems { get; set; }

        // Photo URLs
        public List<string> PhotoUrls { get; set; } = [];

        // Audit Information
        public DateTime CreatedAt { get; set; }

        // Navigation Properties
        public Project? Project { get; set; }
        public User? Author { get; set; }
    }
}
