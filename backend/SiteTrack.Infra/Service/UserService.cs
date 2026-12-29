
using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using System.Security.Claims;

namespace SiteTrack.Infra.Service
{
    public class UserService(
        IUserRepository userRepository,
        IValidator<CreateUserRequestDto> createValidator,
        IValidator<UpdateUserRequestDto> updateValidator,
        IValidator<ChangeUserRoleRequestDto> changeUserRoleValidator,
        IValidator<ChangePasswordRequestDto> changePasswordValidator,
        IFileStorageService fileStorageService,
        IAuditService auditService)
        : IUserService
    {
        public async Task<UserResponseDto> CreateUserAsync(
            CreateUserRequestDto dto,
            int performedByUserId)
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
                throw new DuplicateEmailException("Email already exists.");
            }

            var roleExists = await userRepository.RoleExistsAsync(dto.RoleId);

            if (!roleExists)
            {
                throw new ValidationException(
                    new[]
                    {
                        new FluentValidation.Results.ValidationFailure(
                            "RoleId",
                            "The selected role does not exist.")
                    });
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            var user = UserMapping.ToEntity(dto, passwordHash);

            await userRepository.AddAsync(user);
            await userRepository.SaveChangesAsync();

            var createdUser = await userRepository.GetByIdWithRoleAsync(user.Id);

            if (createdUser == null)
            {
                throw new InvalidOperationException(
                    "User could not be retrieved after creation.");
            }

            await auditService.LogAsync(
                performedByUserId,
                "User Created",
                "User",
                createdUser.Id,
                $"Account for '{createdUser.FullName}' was created with role '{createdUser.Role?.Name ?? "Unknown"}'.");

            return UserMapping.ToResponseDto(createdUser);
        }

        public async Task<List<UserResponseDto>> GetAllUsersAsync()
        {
            var users = await userRepository.GetAllAsync();

            return users
                .Select(u => UserMapping.ToResponseDto(u))
                .ToList();
        }

        public async Task<List<RoleResponseDto>> GetRolesAsync()
        {
            var roles = await userRepository.GetRolesAsync();

            return roles
                .Select(r => new RoleResponseDto(r.Id, r.Name))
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



        public async Task<List<UserResponseDto>> SearchUsersAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return new List<UserResponseDto>();
            }

            var users = await userRepository.SearchAsync(searchTerm.Trim());

            return users
                .Select(u => UserMapping.ToResponseDto(u))
                .ToList();
        }


        public async Task<List<UserLookupDto>> LookupAsync(string? search, string? role)
        {
            var users = await userRepository.LookupActiveAsync(
                search?.Trim(),
                role?.Trim());

            return users
                .Select(UserMapping.ToLookupDto)
                .ToList();
        }



        public async Task<UserResponseDto?> UpdateMyProfileAsync(
            int userId,
            UpdateUserRequestDto dto)
        {
            var validationResult = await updateValidator.ValidateAsync(dto);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            var user = await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                return null;
            }

            var email = dto.Email.Trim().ToLowerInvariant();

            var emailExists = await userRepository
                .EmailExistsForOtherUserAsync(email, userId);

            if (emailExists)
            {
                throw new DuplicateEmailException("Email already exists.");
            }

            user.FullName = dto.FullName.Trim();
            user.Email = email;
            user.PhoneNumber = dto.PhoneNumber.Trim();
            user.JobTitle = dto.JobTitle.Trim();

            await userRepository.UpdateAsync(user);

            var updatedUser = await userRepository.GetByIdWithRoleAsync(userId);

            return updatedUser == null
                ? null
                : UserMapping.ToResponseDto(updatedUser);
        }

        // Changes the role assigned to an existing user.
        public async Task<UserResponseDto?> ChangeUserRoleAsync(  int userId, int roleId,int performedByUserId)
        {
            var validationResult = await changeUserRoleValidator.ValidateAsync(
                new ChangeUserRoleRequestDto(RoleId: roleId));

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            // Prevent Admin from changing their own role.
            if (userId == performedByUserId)
            {
                throw new BadRequestException("You cannot change your own role.");
            }

            var user = await userRepository.GetByIdWithRoleAsync(userId);

            if (user == null)
            {
                return null;
            }

            var roleExists = await userRepository.RoleExistsAsync(roleId);

            if (!roleExists)
            {
                throw new ValidationException(
                    new[]
                    {
                        new FluentValidation.Results.ValidationFailure(
                            "RoleId",
                            "The selected role does not exist.")
                    });
            }

            var oldRoleName = user.Role?.Name ?? "Unknown";

            if (user.RoleId == roleId)
            {
                return UserMapping.ToResponseDto(user);
            }

            if (await userRepository.ManagesOpenProjectAsync(userId))
            {
                throw new BadRequestException(
                    "This user still manages a project. Complete the project before changing the role.");
            }

            user.RoleId = roleId;

            await userRepository.UpdateAsync(user);

            var updatedUser = await userRepository.GetByIdWithRoleAsync(userId);

            if (updatedUser == null)
            {
                return null;
            }

            var newRoleName = updatedUser.Role?.Name ?? "Unknown";

            await auditService.LogAsync(
               performedByUserId,
               "Role Changed",
                "User",
               userId,
             $"Role of '{updatedUser.FullName}' changed from '{oldRoleName}' to '{newRoleName}'.");

            return UserMapping.ToResponseDto(updatedUser);
        }

        // Activates or deactivates a user account.
        public async Task<bool> SetUserActiveStatusAsync(
      int userId,
      bool isActive,
      int performedByUserId)
        {
            var user = await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                return false;
            }

            // Get the user who performed the action.
            var performedByUser = await userRepository
                .GetByIdWithRoleAsync(performedByUserId);

            if (performedByUser == null)
            {
                throw new UnauthorizedException("User not found.");
            }

            // Prevent Admin from deactivating their own account.
            if (userId == performedByUserId &&
                !isActive &&
                performedByUser.Role.Name == "Admin")
            {
                throw new BadRequestException(
                    "Admin cannot deactivate their own account.");
            }

            var wasActive = user.IsActive;

            var result = await userRepository.SetUserActiveStatusAsync(
                userId,
                isActive);

            if (!result)
            {
                return false;
            }

            if (wasActive && !isActive)
            {
                await auditService.LogAsync(
                    performedByUserId,
                    "Account Deactivated",
                    "User",
                    userId,
                    $"Account of '{user.FullName}' was deactivated.");
            }
            else if (!wasActive && isActive)
            {
                await auditService.LogAsync(
                    performedByUserId,
                    "Account Reactivated",
                    "User",
                    userId,
                    $"Account of '{user.FullName}' was reactivated.");
            }

            return true;
        }

        // Uploads a profile photo for the specified user.
        public async Task<UserResponseDto?> UploadProfilePhotoAsync(
            int userId,
            Stream fileStream,
            string fileName,
            long fileLength)
        {
            var user = await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                return null;
            }

            var photoUrl = await fileStorageService.SaveFileAsync(
                fileStream,
                fileName,
                fileLength,
                "users");

            var oldPhotoUrl = user.PhotoUrl;
            user.PhotoUrl = photoUrl;

            await userRepository.UpdateAsync(user);

            if (!string.IsNullOrWhiteSpace(oldPhotoUrl))
            {
                fileStorageService.DeleteFile(oldPhotoUrl);
            }

            var updatedUser = await userRepository.GetByIdWithRoleAsync(userId);

            return updatedUser == null
                ? null
                : UserMapping.ToResponseDto(updatedUser);
        }

        // Changes the authenticated user's password.
        public async Task<bool> ChangeMyPasswordAsync(
            int userId,
            ChangePasswordRequestDto dto)
        {
            var validationResult = await changePasswordValidator.ValidateAsync(dto);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            var user = await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                return false;
            }

            var isCurrentPasswordValid =
                BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash);

            if (!isCurrentPasswordValid)
            {
                throw new BadRequestException("Current password is incorrect.");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);

            await userRepository.UpdateAsync(user);

            return true;
        }
    }
}
