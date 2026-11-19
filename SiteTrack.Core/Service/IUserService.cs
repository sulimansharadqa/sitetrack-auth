using SiteTrack.Core.DTOs;

public interface IUserService
{
    Task<UserResponseDto> CreateUserAsync(CreateUserRequestDto dto);

    Task<List<UserResponseDto>> GetAllUsersAsync();

    Task<UserResponseDto?> GetUserByIdAsync(int userId);

    Task<List<UserResponseDto>> SearchUsersAsync(string searchTerm);

    Task<UserResponseDto?> UpdateMyProfileAsync(
    int userId,
    UpdateUserRequestDto dto);
}