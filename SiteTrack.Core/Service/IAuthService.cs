using SiteTrack.Core.Dtos.JwtDtos;

namespace SiteTrack.Core.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    }
}