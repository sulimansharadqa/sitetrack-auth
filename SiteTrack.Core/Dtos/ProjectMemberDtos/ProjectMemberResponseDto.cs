namespace SiteTrack.Core.DTOs
{
    public class ProjectMemberResponseDto
    {
        public int ProjectId { get; set; }

        public int UserId { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? PhotoUrl { get; set; }

        public string ProjectRole { get; set; } = string.Empty;

        public DateTime JoinedAt { get; set; }
    }
}