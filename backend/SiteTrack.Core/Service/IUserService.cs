using SiteTrack.Core.DTOs;

public interface IUserService
{
    Task<UserResponseDto> CreateUserAsync(CreateUserRequestDto dto, int performedByUserId);

    Task<List<UserResponseDto>> GetAllUsersAsync();

    Task<List<RoleResponseDto>> GetRolesAsync();

    Task<UserResponseDto?> GetUserByIdAsync(int userId);

    Task<List<UserResponseDto>> SearchUsersAsync(string searchTerm);

    Task<List<UserLookupDto>> LookupAsync(string? search, string? role);

    Task<UserResponseDto?> UpdateMyProfileAsync(
    int userId,
    UpdateUserRequestDto dto);
    //changes the role of a user with the specified userId to the new role specified by roleId.
    Task<UserResponseDto?> ChangeUserRoleAsync(
      int userId,
      int roleId,
      int performedByUserId);

    // Deactivates a user account.
    // Changes the active status of a user account.
    Task<bool> SetUserActiveStatusAsync(
     int userId,
     bool isActive,
     int performedByUserId);

    Task<UserResponseDto?> UploadProfilePhotoAsync(
    int userId,
    Stream fileStream,
    string fileName,
    long fileLength);

    Task<bool> ChangeMyPasswordAsync(
    int userId,
    ChangePasswordRequestDto dto);

}