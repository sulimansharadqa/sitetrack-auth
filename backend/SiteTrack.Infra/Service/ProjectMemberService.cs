using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;

namespace SiteTrack.Infra.Service
{
    public class ProjectMemberService(
        IProjectMemberRepository projectMemberRepository,
        IUserRepository userRepository,
        IProjectRepository projectRepository,
        IAuditService auditService)
        : IProjectMemberService
    {
        // Adds a user to a project.
        public async Task AddMemberAsync(
            int projectId,
            int userId,
            string projectRole,
            int requesterId)
        {
            // Check if the project exists.
            var projectExists =
                await projectMemberRepository.ProjectExistsAsync(projectId);

            if (!projectExists)
            {
                throw new NotFoundException("Project not found.");
            }

            // Enforce Completed Project Read-Only Rule.
            if (await projectMemberRepository.IsProjectCompletedAsync(projectId))
            {
                throw new BadRequestException("Completed project is read-only.");
            }

            // Check whether the requester can manage project members.
            await EnsureCanManageMembersAsync(projectId, requesterId);

            // Check if the user exists.
            // Check if the user exists.
            var targetUser = await userRepository.GetByIdAsync(userId);

            if (targetUser == null)
            {
                throw new NotFoundException("User not found.");
            }

            // Prevent adding inactive users to the project.
            if (!targetUser.IsActive)
            {
                throw new BadRequestException(
                    "Cannot add an inactive user to the project.");
            }

            // Check if the user is already a member.
            var isMember =
                await projectMemberRepository.IsMemberAsync(projectId, userId);

            if (isMember)
            {
                throw new ConflictException(
                    "User is already a member of this project.");
            }

            // Validate the project role.
            if (string.IsNullOrWhiteSpace(projectRole))
            {
                throw new BadRequestException(
                    "Project role is required.");
            }

            // Ensure project role does not exceed the database column limit.
            if (projectRole.Trim().Length > 50)
            {
                throw new BadRequestException(
                    "Project role cannot exceed 50 characters.");
            }

            // Create the project member.
            var projectMember = new ProjectMember
            {
                ProjectId = projectId,
                UserId = userId,
                ProjectRole = projectRole.Trim(),
                JoinedAt = DateTime.UtcNow
            };

            // Save the new project member.
            await projectMemberRepository.AddAsync(projectMember);

            // Record the audit event.
            await auditService.LogAsync(
                requesterId,
                "Member Added",
                "Project",
                projectId,
                $"'{targetUser.FullName}' was added to project '{await GetProjectNameAsync(projectId)}' with project role '{projectRole.Trim()}'.");
        }

        // Removes a user from a project.
        public async Task<bool> RemoveMemberAsync(
            int projectId,
            int userId,
            int requesterId)
        {
            // Check if the project exists.
            var projectExists =
                await projectMemberRepository.ProjectExistsAsync(projectId);

            if (!projectExists)
            {
                throw new NotFoundException("Project not found.");
            }

            // Enforce Completed Project Read-Only Rule.
            if (await projectMemberRepository.IsProjectCompletedAsync(projectId))
            {
                throw new BadRequestException("Completed project is read-only.");
            }

            // Check whether the requester can manage project members.
            await EnsureCanManageMembersAsync(projectId, requesterId);

            // Check if the user is a member of the project.
            var isMember =
                await projectMemberRepository.IsMemberAsync(projectId, userId);

            if (!isMember)
            {
                throw new NotFoundException(
                    "User is not a member of this project.");
            }

            // Get the project manager's ID.
            var managerId =
                await projectMemberRepository.GetProjectManagerIdAsync(projectId);

            // Prevent the project manager from removing themselves.
            if (managerId == userId)
            {
                throw new BadRequestException(
                    "The project manager cannot remove themselves from the project.");
            }

            // Remove the project member.
            var result = await projectMemberRepository.RemoveAsync(projectId, userId);

            if (result)
            {
                // Record the audit event only after successful removal.
                var removedUser = await userRepository.GetByIdAsync(userId);

                await auditService.LogAsync(
                    requesterId,
                    "Member Removed",
                    "Project",
                    projectId,
                    $"'{removedUser?.FullName}' was removed from project '{await GetProjectNameAsync(projectId)}'.");
            }

            return result;
        }

        // Gets the project name used in audit details.
        private async Task<string> GetProjectNameAsync(int projectId)
        {
            var project = await projectRepository.GetByIdAsync(projectId);

            return project?.Name ?? string.Empty;
        }

        // Gets all members of a project.
        public async Task<List<ProjectMemberResponseDto>> GetProjectMembersAsync(
            int projectId,
            int requesterId)
        {
            // Check if the project exists.
            var projectExists =
                await projectMemberRepository.ProjectExistsAsync(projectId);

            if (!projectExists)
            {
                throw new NotFoundException("Project not found.");
            }

            // Check whether the requester can view project members.
            await EnsureCanViewMembersAsync(projectId, requesterId);

            // Get all project members.
            var members =
                await projectMemberRepository.GetProjectMembersAsync(projectId);

            // Map project members to response DTOs.
            return members.Select(pm => new ProjectMemberResponseDto
            (
                ProjectId: pm.ProjectId,
                UserId: pm.UserId,
                FullName: pm.User.FullName,
                Email: pm.User.Email,
                PhotoUrl: pm.User.PhotoUrl,
                ProjectRole: pm.ProjectRole,
                JoinedAt: pm.JoinedAt
            )).ToList();
        }

        // Checks whether the requester can manage project members.
        private async Task EnsureCanManageMembersAsync(
            int projectId,
            int requesterId)
        {
            // Get the requester's information and role.
            var requester =
                await userRepository.GetByIdWithRoleAsync(requesterId);

            if (requester == null)
            {
                throw new UnauthorizedException("User not found.");
            }

            // Admin can manage members in all projects.
            if (requester.Role.Name == "Admin")
            {
                return;
            }

            // Get the project manager's ID.
            var managerId =
                await projectMemberRepository.GetProjectManagerIdAsync(projectId);

            // Only the project manager can manage this project's members.
            if (managerId != requesterId)
            {
                throw new ForbiddenException(
                    "You are not allowed to manage members of this project.");
            }
        }

        // Checks whether the requester can view project members.
        private async Task EnsureCanViewMembersAsync(
            int projectId,
            int requesterId)
        {
            // Get the requester's information and role.
            var requester =
                await userRepository.GetByIdWithRoleAsync(requesterId);

            if (requester == null)
            {
                throw new UnauthorizedException("User not found.");
            }

            // Admin can view members of all projects.
            if (requester.Role.Name == "Admin")
            {
                return;
            }

            // Get the project manager's ID.
            var managerId =
                await projectMemberRepository.GetProjectManagerIdAsync(projectId);

            // Allow the project manager to view members.
            if (managerId == requesterId)
            {
                return;
            }

            // Check if the requester is a project member.
            var isMember =
                await projectMemberRepository.IsMemberAsync(
                    projectId,
                    requesterId);

            if (!isMember)
            {
                throw new ForbiddenException(
                    "You are not allowed to view members of this project.");
            }
        }
    }
}
