using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    }
}