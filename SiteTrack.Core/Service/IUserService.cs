using SiteTrack.Core.DTOs;

public interface IUserService
{
    Task<UserResponseDto> CreateUserAsync(CreateUserRequestDto dto);

    Task<List<UserResponseDto>> GetAllUsersAsync();

    Task<UserResponseDto?> GetUserByIdAsync(int userId);
}