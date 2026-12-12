using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;


namespace SiteTrack.Infra.Service
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthService(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }
        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
        {

            // Normalize email before searching.
            var normalizedEmail = dto.Email?.Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(normalizedEmail) ||
              string.IsNullOrWhiteSpace(dto.Password))
            {
                throw new UnauthorizedException("Invalid email or password.");
            }


            var user = await _context.Users
                .Include(u => u.Role)
                .SingleOrDefaultAsync(u => u.Email == normalizedEmail);
            if (user == null)
            {
                throw new UnauthorizedException("Invalid email or password.");
            }

            if (!user.IsActive)
            {
                throw new UnauthorizedException("Your account is deactivated.");
            }
            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                throw new UnauthorizedException("Invalid email or password.");
            }

            var jwtKey = _configuration["Jwt:Key"];
            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];
            var expirationMinutes = _configuration["Jwt:ExpirationMinutes"];


            if (string.IsNullOrWhiteSpace(jwtKey) ||
                string.IsNullOrWhiteSpace(issuer) ||
                string.IsNullOrWhiteSpace(audience) ||
                string.IsNullOrWhiteSpace(expirationMinutes))
            {
                throw new InvalidOperationException("JWT settings are missing.");
            }

            if (!int.TryParse(expirationMinutes, out var minutes) || minutes <= 0)
            {
                throw new InvalidOperationException("JWT expiration must be a positive number.");
            }
            var keyBytes = Convert.FromBase64String(jwtKey);

            var securityKey = new SymmetricSecurityKey(keyBytes);

            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role.Name)
             };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(minutes),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = credentials
            };

            var tokenHandler = new JwtSecurityTokenHandler();

            var token = tokenHandler.CreateToken(tokenDescriptor);

            var jwtToken = tokenHandler.WriteToken(token);
            return new LoginResponseDto
            (
                Token: jwtToken,
                Email: user.Email,
                FullName: user.FullName,
                Role: user.Role.Name
            );

        }
    }
}