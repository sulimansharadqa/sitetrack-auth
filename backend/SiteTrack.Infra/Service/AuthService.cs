using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Service;
using SiteTrack.Infra.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;


namespace SiteTrack.Infra.Service
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IValidator<RegisterRequestDto> _registerValidator;

        public AuthService(
            AppDbContext context,
            IConfiguration configuration,
            IValidator<RegisterRequestDto> registerValidator)
        {
            _context = context;
            _configuration = configuration;
            _registerValidator = registerValidator;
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

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                throw new UnauthorizedException("Invalid email or password.");
            }

            if (!user.IsActive)
            {
                throw new UnauthorizedException("Your account is deactivated.");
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

        public async Task RegisterAsync(RegisterRequestDto dto)
        {
            var validationResult = await _registerValidator.ValidateAsync(dto);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            // Login searches for the email in this form.
            var email = dto.Email.Trim().ToLowerInvariant();

            if (await _context.Users.AnyAsync(u => u.Email == email))
            {
                throw new DuplicateEmailException("This email is already registered.");
            }

            // The role is never read from the request, so nobody can register as an admin.
            var role = await _context.Roles.SingleAsync(r => r.Name == "Site Engineer");

            _context.Users.Add(new User
            {
                RoleId = role.Id,
                FullName = dto.FullName.Trim(),
                Email = email,
                PhoneNumber = dto.PhoneNumber.Trim(),
                JobTitle = dto.JobTitle.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
            });

            await _context.SaveChangesAsync();
        }
    }
}