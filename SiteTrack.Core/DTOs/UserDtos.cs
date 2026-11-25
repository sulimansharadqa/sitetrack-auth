namespace SiteTrack.Core.DTOs
{
    public record ChangePasswordRequestDto
    (
         string CurrentPassword,
         string NewPassword,
         string ConfirmNewPassword
    );

    public record CreateUserRequestDto
     (string FullName,
         string Email,
         string PhoneNumber,
         string JobTitle,
         int RoleId,
         string Password
    );

    public record UpdateUserRequestDto
    (   string FullName ,

         string Email ,

         string PhoneNumber ,

         string? PhotoUrl 
    );
    public record UpdateUserStatusRequestDto
    (
         bool IsActive
    );

    public record UserResponseDto
    (
         int Id,

         string FullName,

         string Email,

         string PhoneNumber,

         string JobTitle,

         string? PhotoUrl,

         string Role,

         bool IsActive,

         DateTime CreatedAt
    );
}
