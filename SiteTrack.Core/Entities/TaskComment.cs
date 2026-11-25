namespace SiteTrack.Core.Entities
{
    public class TaskComment
    {
        public int Id { get; set; }

        public string Text { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // Foreign Keys
        public int TaskId { get; set; }
        public int AuthorId { get; set; }

        // Navigation Properties
        public ProjectTask? Task { get; set; }
        public User? Author { get; set; }
    }
}