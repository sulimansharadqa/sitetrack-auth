namespace SiteTrack.Core.Entities
{
    public class ProjectDocument
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public int Version { get; set; } = 1;
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        // Foregin Keys
        public int ProjectId { get; set; }
        public Project? Project { get; set; }

        public int UploadedById { get; set; }
        public User? UploadedBy { get; set; }
    }
}
