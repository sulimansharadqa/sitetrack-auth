namespace SiteTrack.Core.DTOs
{
    public record LoginRequestDto(
         string Email,
         string Password
    );

    public record LoginResponseDto(
         string Token,
         string Email,
         string FullName,
         string Role
    );

    public record RegisterRequestDto(
        string FullName,
        string Email,
        string PhoneNumber,
        string JobTitle,
        string Password,
        string ConfirmPassword
    );

    public record ForgotPasswordRequestDto(
    string Email
    );

    public record ResetPasswordRequestDto(
        string Token,
        string Password,
        string ConfirmPassword
    );
}