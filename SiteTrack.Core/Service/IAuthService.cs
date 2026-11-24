using SiteTrack.Core.Dtos.JwtDtos;

namespace SiteTrack.Core.Service
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    }
}