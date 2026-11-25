namespace SiteTrack.Core.DTOs
{
    public record LoginRequestDto
    (
         string Email,

         string Password
    );

    public record LoginResponseDto
    (
         string Token,

         string Email,

         string FullName,

         string Role
    );
}
