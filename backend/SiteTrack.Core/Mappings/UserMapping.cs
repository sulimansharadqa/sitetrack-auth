using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;


namespace SiteTrack.Core.Mappings
{
    public static class UserMapping
    {
        // Maps CreateUserRequestDto to User entity to store in the database
        public static User ToEntity(
            CreateUserRequestDto dto,
            string passwordHash)
        {
            return new User
            {
                FullName = dto.FullName,
                Email = dto.Email.Trim().ToLowerInvariant(),
                PhoneNumber = dto.PhoneNumber,
                JobTitle = dto.JobTitle,
                RoleId = dto.RoleId,
                PasswordHash = passwordHash,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
        }



        // Maps User entity to UserResponseDto to send back to the client
        public static UserResponseDto ToResponseDto(User user)
        {
            return new UserResponseDto
            (
                Id: user.Id,
                FullName: user.FullName,
                Email: user.Email,
                PhoneNumber: user.PhoneNumber,
                JobTitle: user.JobTitle,
                PhotoUrl: user.PhotoUrl,
                Role: user.Role.Name,
                IsActive: user.IsActive,
                CreatedAt: user.CreatedAt
            );

        }

        public static UserLookupDto ToLookupDto(User user)
        {
            return new UserLookupDto(
                user.Id,
                user.FullName,
                user.Email,
                user.JobTitle,
                user.Role.Name,
                user.PhotoUrl);
        }


    }
}