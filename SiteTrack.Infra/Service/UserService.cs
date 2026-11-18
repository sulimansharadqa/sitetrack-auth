using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Services;
using SiteTrack.Infra.Mappings;
using SiteTrack.Infra.Repository;
namespace SiteTrack.Infra.Service
{
    public class UserService(
    IUserRepository userRepository,
    IValidator<CreateUserRequestDto> createValidator)
    : IUserService
    {
        public async Task<UserResponseDto> CreateUserAsync(CreateUserRequestDto dto)
        {


            var validationResult = await createValidator.ValidateAsync(dto);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }
            var email = dto.Email.Trim().ToLowerInvariant();

            var emailExists = await userRepository.EmailExistsAsync(email);

            if (emailExists)
            {
                throw new DuplicateEmailException();
            }


            var roleExists = await userRepository.RoleExistsAsync(dto.RoleId);

            if (!roleExists)
            {
                throw new InvalidOperationException("Role does not exist.");
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = UserMapping.ToEntity(dto, passwordHash);

            await userRepository.AddAsync(user);

            await userRepository.SaveChangesAsync();

            var createdUser = await userRepository.GetByIdWithRoleAsync(user.Id);

            if (createdUser == null)
            {
                throw new InvalidOperationException("User could not be retrieved after creation.");
            }

            return UserMapping.ToResponseDto(createdUser);




        }
        public async Task<List<UserResponseDto>> GetAllUsersAsync()
        {
            var users = await userRepository.GetAllAsync();
            return users
                .Select(u => UserMapping.ToResponseDto(u))
                .ToList();
        }

        public async Task<UserResponseDto?> GetUserByIdAsync(int userId)
        {
            var user = await userRepository.GetByIdWithRoleAsync(userId);

            if (user == null)
            {
                return null;
            }

            return UserMapping.ToResponseDto(user);
        }


    }
}