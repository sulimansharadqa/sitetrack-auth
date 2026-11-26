using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using SiteTrack.Core.Mappings;
using SiteTrack.Infra.Repository;
namespace SiteTrack.Infra.Service
{
    public class UserService(
     IUserRepository userRepository,
     IValidator<CreateUserRequestDto> createValidator,
     IValidator<UpdateUserRequestDto> updateValidator,
     IValidator<ChangeUserRoleRequestDto> changeUserRoleValidator,
     IValidator<ChangePasswordRequestDto> changePasswordValidator,
          IFileStorageService fileStorageService)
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




        // Searches for users based on the provided search term.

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
            user.PhotoUrl = dto.PhotoUrl;

         
            await userRepository.UpdateAsync(user);

            var updatedUser = await userRepository.GetByIdWithRoleAsync(userId);

            return updatedUser == null
                ? null
                : UserMapping.ToResponseDto(updatedUser);
        }

        // Changes the role assigned to an existing user.
        public async Task<UserResponseDto?> ChangeUserRoleAsync(
            int userId,
            int roleId)
        {
            // Validate the incoming role ID.
              var validationResult = await changeUserRoleValidator.ValidateAsync(
                  new ChangeUserRoleRequestDto ( RoleId : roleId ));

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            // Retrieve the user from the database.
            var user = await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                return null;
            }

            // Check whether the requested role exists.
            var roleExists = await userRepository.RoleExistsAsync(roleId);

            if (!roleExists)
            {
                // Return a validation error when the role does not exist.
                throw new ValidationException(
                    new[]
                    {
        new FluentValidation.Results.ValidationFailure(
            "RoleId",
            "The selected role does not exist.")
                    });
            }

            // Update the user's role.
            user.RoleId = roleId;

            // Save the changes to the database.
            await userRepository.UpdateAsync(user);

            // Retrieve the updated user with role information.
            var updatedUser = await userRepository.GetByIdWithRoleAsync(userId);

            return updatedUser == null
                ? null
                : UserMapping.ToResponseDto(updatedUser);
        }

     
        // Activates or deactivates a user account.
        public async Task<bool> SetUserActiveStatusAsync(
            int userId,
            bool isActive)
        {
            // Update the user's active status through the repository.
            var result = await userRepository.SetUserActiveStatusAsync(
                userId,
                isActive);

            // Return false if the user does not exist.
            if (!result)
            {
                return false;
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
            // Find the user.
            var user = await userRepository.GetByIdAsync(userId);

            if (user == null)
                return null;

            // Save the new profile photo.
            var photoUrl = await fileStorageService.SaveFileAsync(
                fileStream,
                fileName,
                fileLength,
                "users");

            // Keep the old photo URL.
            var oldPhotoUrl = user.PhotoUrl;

            // Update the user's photo URL.
            user.PhotoUrl = photoUrl;

            // Save the changes in the database.
            await userRepository.UpdateAsync(user);

            // Delete the old photo after the new one is saved.
            if (!string.IsNullOrWhiteSpace(oldPhotoUrl))
            {
                fileStorageService.DeleteFile(oldPhotoUrl);
            }

            // Get the updated user with role information.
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
            // Validate the request.
            var validationResult = await changePasswordValidator.ValidateAsync(dto);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            // Find the user.
            var user = await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                return false;
            }

            // Verify the current password.
            var isCurrentPasswordValid =
                BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash);

            if (!isCurrentPasswordValid)
            {
                throw new BadRequestException("Current password is incorrect.");
            }

            // Hash and save the new password.
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);

            await userRepository.UpdateAsync(user);

            return true;
        }





    }
}