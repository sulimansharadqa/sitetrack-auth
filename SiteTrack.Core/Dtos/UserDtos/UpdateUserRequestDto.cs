namespace SiteTrack.Core.Dtos.UserDtos
{
    public class UpdateUserRequestDto
    {
        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public string? PhotoUrl { get; set; }

        public string? Password { get; set; }
    }
}