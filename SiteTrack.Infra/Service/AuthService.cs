using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.Services;
using SiteTrack.Infra.Data;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SiteTrack.Core.Dtos.JwtDtos;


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
            var user = await _context.Users
     .Include(u => u.Role)
     .SingleOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null)
            {
                throw new UnauthorizedAccessException("Invalid email or password.");
            }
          
        if (!user.IsActive)
            {
                 throw new UnauthorizedAccessException("Your account is deactivated.");
            }
            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                throw new UnauthorizedAccessException("Invalid email or password.");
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


            var credentials = new SigningCredentials(securityKey,  SecurityAlgorithms.HmacSha256);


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
            {
                Token = jwtToken,
                Email = user.Email,
                FullName = user.FullName,
                Role = user.Role.Name
            };

        }


    }
}