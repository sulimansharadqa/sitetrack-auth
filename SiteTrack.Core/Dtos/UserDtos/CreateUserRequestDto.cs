using System.ComponentModel.DataAnnotations;

namespace SiteTrack.Core.Dtos.UserDtos
{
    public class CreateUserRequestDto
    {
    
        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

     
        public string PhoneNumber { get; set; } = string.Empty;

        public string JobTitle { get; set; } = string.Empty;

        public int RoleId { get; set; }


        public string Password { get; set; } = string.Empty;
    }
}