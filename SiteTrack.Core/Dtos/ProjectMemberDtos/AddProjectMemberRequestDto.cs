namespace SiteTrack.Core.DTOs
{
    public class AddProjectMemberRequestDto
    {
        public int UserId { get; set; }

        public string ProjectRole { get; set; } = string.Empty;
    }
}