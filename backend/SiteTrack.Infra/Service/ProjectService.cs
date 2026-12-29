
using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;

namespace SiteTrack.Infra.Service
{
    public class ProjectService(
        IProjectRepository projectRepository,
        IValidator<CreateProjectDto> createValidator,
        IValidator<UpdateProjectDto> updateValidator,
        IAuditService auditService,
        IFileStorageService fileStorageService,
        IUserRepository userRepository) : IProjectService
    {
        private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB

        public async Task<PageResult<ProjectListItemDto>> GetPageAsync(
            ProjectQueryParameters parameters,
            int currentUserId,
            string currentUserRole)
        {
            return await projectRepository.GetPageAsync(parameters, currentUserId, currentUserRole);
        }

        // Checks project existence and enforces 403 for non-members
        public async Task<ProjectDetailDto> GetByIdAsync(
            int id, int currentUserId,
            string currentUserRole)
        {
            var project = await projectRepository.GetByIdWithDetailsAsync(id)
                ?? throw new NotFoundException($"Project with Id {id} was not found.");

            // Enforce EnsureMemberOrAdminAsync on GetById (non-member gets 403 Forbidden)
            await EnsureMemberOrAdminAsync(id, currentUserId, currentUserRole);

            return project.ToDetailDto();
        }

        // Validates DTO, checks Code uniqueness, and auto-adds creator PM to ProjectMembers
        public async Task<ProjectDetailDto> CreateAsync(
            CreateProjectDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await createValidator.ValidateAndThrowAsync(dto);

            // Check Code uniqueness
            var codeExists = await projectRepository.CodeExistsAsync(dto.Code);
            if (codeExists)
                throw new ConflictException($"A project with code '{dto.Code}' already exists.");

            var managerId = currentUserId;

            if (string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase) && dto.ManagerId is int chosenId)
            {
                var manager = await userRepository.GetByIdWithRoleAsync(chosenId);
                if (manager is null || !manager.IsActive || manager.Role.Name != "Project Manager")
                    throw new BadRequestException("The manager must be an active Project Manager.");

                managerId = chosenId;
            }

            var project = dto.ToEntity(managerId);

            // Auto-add the project's manager to ProjectMembers on creation
            project.Members.Add(new ProjectMember
            {
                UserId = managerId,
                ProjectRole = "Project Manager",
                JoinedAt = DateTime.UtcNow
            });

            var createdProject = await projectRepository.CreateAsync(project);

            var projectDetails = await projectRepository.GetByIdWithDetailsAsync(createdProject.Id);

            await auditService.LogAsync(
                currentUserId,
                "Project Created",
                "Project",
                createdProject.Id,
                $"Project '{createdProject.Name}' with code '{createdProject.Code}' was created.");

            return projectDetails!.ToDetailDto();
        }

        // Update project details + Read Only Rule
        public async Task UpdateAsync(
            int id,
            UpdateProjectDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await updateValidator.ValidateAndThrowAsync(dto);

            var project = await projectRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Project with ID {id} was not found.");

            // Only Admin or the project assigned Manager can edit it
            if (!string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase) &&
                project.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can edit this project.");
            }

            // Enforce Completed Project Read-Only Rule
            if (project.Status == ProjectStatus.Completed)
                throw new BadRequestException("Completed project is read-only.");

            project.UpdateFromDto(dto);

            // Only Admin can give the project to another manager; no value keeps the current one.
            if (string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase) &&
                dto.ManagerId is int newManagerId && newManagerId != project.ManagerId)
            {
                var manager = await userRepository.GetByIdWithRoleAsync(newManagerId);

                if (manager is null || !manager.IsActive || manager.Role.Name != "Project Manager")
                    throw new BadRequestException("The manager must be an active Project Manager.");

                project.ManagerId = newManagerId;

                if (!await projectRepository.IsUserMemberOrManagerAsync(id, newManagerId))
                    project.Members.Add(new ProjectMember
                    {
                        UserId = newManagerId,
                        ProjectRole = "Project Manager",
                        JoinedAt = DateTime.UtcNow
                    });
            }

            await projectRepository.UpdateAsync(project);

            await auditService.LogAsync(
                currentUserId,
                "Project Updated",
                "Project",
                id,
                $"Project '{project.Name}' with code '{project.Code}' was updated.");
        }


        // PATCH /api/projects/{id}/status: Change status between Planning, Active, OnHold, Completed
        public async Task ChangeStatusAsync(
            int id,
            ProjectStatus newStatus,
            int currentUserId,
            string currentUserRole)
        {
            if (!Enum.IsDefined(newStatus))
                throw new BadRequestException("Invalid project status.");

            var project = await projectRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Project with ID {id} was not found.");

            // Permissions check: Only Admin or the project's assigned Manager can change its status
            if (!string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase) &&
                project.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can change this project's status.");
            }

            // Section 5.1: Completed project becomes read-only
            if (project.Status == ProjectStatus.Completed)
            {
                throw new BadRequestException("Completed project is read-only.");
            }

            var previousStatus = project.Status;

            project.Status = newStatus;
            await projectRepository.UpdateAsync(project);

            await auditService.LogAsync(
                currentUserId,
                "Project Status Changed",
                "Project",
                id,
                $"Project '{project.Name}' status changed from '{previousStatus}' to '{newStatus}'.");
        }


        // Delete project (Admin only)
        public async Task DeleteAsync(int id, int currentUserId, string currentUserRole)
        {
            if (!string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Only administrators can delete a project.");

            var project = await projectRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Project with ID {id} was not found.");

            if (project.Status == ProjectStatus.Completed)
                throw new BadRequestException("Completed project is read-only.");

            await projectRepository.DeleteAsync(id);

            await auditService.LogAsync(
                currentUserId,
                "Project Deleted",
                "Project",
                id,
                $"Project '{project.Name}' with code '{project.Code}' was deleted.");
        }

        // Helper: Throws 403 Forbidden if user is not Admin or a project member/manager
        public async Task EnsureMemberOrAdminAsync(
            int projectId,
            int currentUserId,
            string currentUserRole)
        {
            // Admin has access to all projects
            if (string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase))
                return;

            var isMemberOrManager = await projectRepository.IsUserMemberOrManagerAsync(projectId, currentUserId);

            if (!isMemberOrManager)
                throw new ForbiddenException("You are not a member of this project.");
        }

        // Helper: Throws 400 BadRequest if project is Completed (usable by Task, Snag, and Report services)
        public async Task EnsureProjectNotCompletedAsync(int projectId)
        {
            var project = await projectRepository.GetByIdAsync(projectId)
                ?? throw new NotFoundException($"Project with ID {projectId} was not found.");

            if (project.Status == ProjectStatus.Completed)
                throw new BadRequestException("Completed project is read-only.");
        }

        // Cover photo upload endpoint integration (<= 2 MB limit + image extensions)
        public async Task<string> UploadCoverPhotoAsync(
            Stream stream,
            string fileName,
            long length)
        {
            return await fileStorageService.SaveFileAsync(
                stream,
                fileName,
                length,
                "projects");
        }

        // DELETE /api/projects/{id}/cover: Remove project cover photo
        public async Task DeleteCoverPhotoAsync(
            int id,
            int currentUserId,
            string currentUserRole)
        {
            var project = await projectRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Project with ID {id} was not found.");

            if (!string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase) &&
                project.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can remove this project's cover photo.");
            }

            if (project.Status == ProjectStatus.Completed)
                throw new BadRequestException("Completed project is read-only.");

            if (string.IsNullOrWhiteSpace(project.CoverPhotoUrl))
                return;

            var oldCoverUrl = project.CoverPhotoUrl;
            project.CoverPhotoUrl = null;
            await projectRepository.UpdateAsync(project);

            fileStorageService.DeleteFile(oldCoverUrl);

            await auditService.LogAsync(
                currentUserId,
                "Project Cover Removed",
                "Project",
                id,
                $"Cover photo removed for project '{project.Name}'.");
        }
    }
}
