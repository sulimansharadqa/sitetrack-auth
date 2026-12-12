
using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Infra.Service
{
    public class ProjectService(
        IProjectRepository projectRepository,
        IValidator<CreateProjectDto> createValidator,
        IValidator<UpdateProjectDto> updateValidator,
        IAuditService auditService) : IProjectService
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
            int currentUserId)
        {
            await createValidator.ValidateAndThrowAsync(dto);

            // Check Code uniqueness
            var codeExists = await projectRepository.CodeExistsAsync(dto.Code);
            if (codeExists)
                throw new ConflictException($"A project with code '{dto.Code}' already exists.");

            var project = dto.ToEntity(currentUserId);

            // Auto-add creator Project Manager to ProjectMembers on creation
            project.Members.Add(new ProjectMember
            {
                UserId = currentUserId,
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
        public async Task DeleteAsync(int id, string currentUserRole)
        {
            if (!string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Only administrators can delete a project.");

            var project = await projectRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Project with ID {id} was not found.");

            if (project.Status == ProjectStatus.Completed)
                throw new BadRequestException("Completed project is read-only.");

            await projectRepository.DeleteAsync(id);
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
            if (length <= 0 || length > MaxPhotoBytes)
                throw new InvalidFileException("Cover photo must not exceed 2 MB.");

            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            if (!AllowedImageExtensions.Contains(extension))
                throw new InvalidFileException("Only [.jpg, .jpeg, .png, .webp] image files are allowed.");

            var folder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                "projects");

            Directory.CreateDirectory(folder);

            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(folder, uniqueFileName);

            await using var fileStream = File.Create(filePath);
            await stream.CopyToAsync(fileStream);

            return $"/uploads/projects/{uniqueFileName}";
        }
    }
}
