namespace SiteTrack.Core.DTOs
{
    public record ChangePasswordRequestDto
    (
         string CurrentPassword,
         string NewPassword,
         string ConfirmNewPassword
    );

    /// <summary>Admin payload to create a new staff account.</summary>
    /// <param name="FullName">Staff full name (max 100 chars).</param>
    /// <param name="Email">Unique email address (max 150 chars).</param>
    /// <param name="PhoneNumber">Phone number (max 20 chars).</param>
    /// <param name="JobTitle">Job title (max 100 chars).</param>
    /// <param name="RoleId">Seeded role ID: 1 = Admin, 2 = Project Manager, 3 = Site Engineer.</param>
    /// <param name="Password">Initial password (minimum 8 chars).</param>
    public record CreateUserRequestDto(
        string FullName,
        string Email,
        string PhoneNumber,
        string JobTitle,
        int RoleId,
        string Password
    );

    public record UpdateUserRequestDto(
        string FullName,
        string Email,
        string PhoneNumber,
        string JobTitle
    );
    public record UpdateUserStatusRequestDto(bool IsActive);

    public record UserResponseDto(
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

    /// <summary>
    /// Short user info for member and manager pickers (active users only).
    /// </summary>
    public record UserLookupDto(
        int Id,
        string FullName,
        string Email,
        string JobTitle,
        string Role,
        string? PhotoUrl
    );



}
