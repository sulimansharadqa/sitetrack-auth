using FluentValidation;
using Microsoft.Extensions.Logging;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using SiteTrack.Core.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SiteTrack.Infra.Service
{
    public class SnagService(
        ISnagRepository snagRepository,
        IProjectRepository projectRepository,
        IProjectService projectService,
        IUserRepository userRepository,
        IFileStorageService fileStorageService,
        IValidator<CreateSnagDto> createValidator,
        IValidator<AssignSnagDto> assignValidator,
        IValidator<MarkSnagFixedDto> markFixedValidator,
        IValidator<ReopenSnagDto> reopenValidator,
        ILogger<SnagService> logger) : ISnagService
    {
        // 1. GET /api/projects/{projectId}/snags (Member or Admin)
        public async Task<List<SnagResponseDto>> GetByProjectAsync(
            int projectId,
            SnagFilterDto? filters,
            int currentUserId,
            string currentUserRole)
        {
            var project = await projectRepository.GetByIdAsync(projectId)
                ?? throw new NotFoundException($"Project with ID {projectId} was not found.");

            // Verify project membership (403 for non-members)
            await projectService.EnsureMemberOrAdminAsync(projectId, currentUserId, currentUserRole);

            var snags = await snagRepository.GetByProjectAsync(projectId, filters);
            return snags.Select(s => s.ToResponseDto()).ToList();
        }

        // 2. GET /api/snags/{id} (Member or Admin)
        public async Task<SnagResponseDto> GetByIdAsync(
            int id,
            int currentUserId,
            string currentUserRole)
        {
            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            // Verify project membership (403 for non-members)
            await projectService.EnsureMemberOrAdminAsync(snag.ProjectId, currentUserId, currentUserRole);

            return snag.ToResponseDto();
        }

        // 3. Log a snag — FR-18 (Any project member or Admin; initial status: Open; photo mandatory)
        public async Task<SnagResponseDto> CreateAsync(
            int projectId,
            CreateSnagDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await createValidator.ValidateAndThrowAsync(dto);

            var project = await projectRepository.GetByIdAsync(projectId)
                ?? throw new NotFoundException($"Project with ID {projectId} was not found.");

            // 1. Verify project is not Completed (Section 5.1 Completed project is read-only)
            await projectService.EnsureProjectNotCompletedAsync(projectId);

            // 2. Verify project membership (403 Forbidden for non-members)
            await projectService.EnsureMemberOrAdminAsync(projectId, currentUserId, currentUserRole);

            // 3. Save mandatory original photo using shared IFileStorageService
            var photoUrl = await fileStorageService.SaveFileAsync(
                dto.Photo.OpenReadStream(),
                dto.Photo.FileName,
                dto.Photo.Length,
                "snags");

            // 4. Create entity (Status initialized to Open, ReportedById = currentUserId)
            var snag = dto.ToEntity(projectId, currentUserId, photoUrl);
            var created = await snagRepository.CreateAsync(snag);

            logger.LogInformation("Snag #{SnagId} logged in project #{ProjectId} by user #{UserId}",
                created.Id, projectId, currentUserId);

            return created.ToResponseDto();
        }

        // 4. Assign snag — FR-19 (Project Manager of project or Admin only; status: Open -> Assigned)
        public async Task<SnagResponseDto> AssignAsync(
            int id,
            AssignSnagDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await assignValidator.ValidateAndThrowAsync(dto);

            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            // 1. Verify project is not Completed (Read-Only check)
            await projectService.EnsureProjectNotCompletedAsync(snag.ProjectId);

            // 2. Permissions check: Only Project Manager of this project or Admin can assign
            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            var project = snag.Project ?? await projectRepository.GetByIdAsync(snag.ProjectId);
            if (!isAdmin && project?.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can assign snags for this project.");
            }

            // 3. Table 5.2 State Machine Check: Must be in Open status
            if (snag.Status != SnagStatus.Open)
            {
                throw new BadRequestException($"Cannot assign snag in status '{snag.Status}'. Snags can only be assigned from 'Open' status.");
            }

            // 4. Verify Assignee exists and is active
            var assignee = await userRepository.GetByIdAsync(dto.AssignedToId);
            if (assignee is null || !assignee.IsActive)
            {
                throw new BadRequestException("The assigned user account does not exist or is inactive.");
            }

            // 5. Verify Assignee is an assigned member of this project
            var isAssigneeMember = await projectRepository.IsUserMemberOrManagerAsync(snag.ProjectId, dto.AssignedToId);
            if (!isAssigneeMember)
            {
                throw new BadRequestException("The assignee must be an assigned member of this project.");
            }

            // 6. Transition state: Open -> Assigned
            snag.AssignedToId = dto.AssignedToId;
            snag.DueDate = SnagMapping.EnsureUtc(dto.DueDate);
            snag.Status = SnagStatus.Assigned;

            await snagRepository.UpdateAsync(snag);

            // 7. Notification & Email Hook (Mohammad Malkawi connects INotificationService & IEmailService in Phase 4)
            logger.LogInformation("Snag #{SnagId} assigned to user #{AssigneeId} with DueDate {DueDate}",
                snag.Id, dto.AssignedToId, snag.DueDate);

            return snag.ToResponseDto();
        }

        // 5. Mark snag fixed — FR-19 (Assignee or Admin only; status: Assigned -> Fixed; AfterPhoto mandatory)
        public async Task<SnagResponseDto> MarkFixedAsync(
            int id,
            MarkSnagFixedDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await markFixedValidator.ValidateAndThrowAsync(dto);

            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            // 1. Verify project is not Completed
            await projectService.EnsureProjectNotCompletedAsync(snag.ProjectId);

            // 2. Permissions check: Assignee only or Admin
            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            if (!isAdmin && snag.AssignedToId != currentUserId)
            {
                throw new ForbiddenException("Only the assigned engineer or an Admin can mark this snag as fixed.");
            }

            // 3. Table 5.2 State Machine Check: Must be in Assigned status
            if (snag.Status != SnagStatus.Assigned)
            {
                throw new BadRequestException($"Cannot mark snag as fixed from status '{snag.Status}'. Snag must be in 'Assigned' status.");
            }

            // 4. Save mandatory After photo using shared IFileStorageService
            var afterPhotoUrl = await fileStorageService.SaveFileAsync(
                dto.AfterPhoto.OpenReadStream(),
                dto.AfterPhoto.FileName,
                dto.AfterPhoto.Length,
                "snags");

            // 5. Transition state: Assigned -> Fixed
            snag.AfterPhotoUrl = afterPhotoUrl;
            snag.Status = SnagStatus.Fixed;

            await snagRepository.UpdateAsync(snag);

            logger.LogInformation("Snag #{SnagId} marked as fixed by user #{UserId}", snag.Id, currentUserId);

            return snag.ToResponseDto();
        }

        // 6. Verify and Close snag — FR-20 (Project Manager of project or Admin only; status: Fixed -> Closed; Closed is final)
        public async Task<SnagResponseDto> VerifyAsync(
            int id,
            int currentUserId,
            string currentUserRole)
        {
            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            // 1. Verify project is not Completed
            await projectService.EnsureProjectNotCompletedAsync(snag.ProjectId);

            // 2. Permissions check: Project Manager of project or Admin only
            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            var project = snag.Project ?? await projectRepository.GetByIdAsync(snag.ProjectId);
            if (!isAdmin && project?.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can verify and close snags for this project.");
            }

            // 3. Table 5.2 State Machine Check: Must be in Fixed status
            if (snag.Status != SnagStatus.Fixed)
            {
                throw new BadRequestException($"Cannot verify snag in status '{snag.Status}'. Snags can only be verified from 'Fixed' status.");
            }

            // 4. Transition state: Fixed -> Closed (Closed is final, record ClosedAt in UTC)
            snag.Status = SnagStatus.Closed;
            snag.ClosedAt = DateTime.UtcNow;

            await snagRepository.UpdateAsync(snag);

            logger.LogInformation("Snag #{SnagId} verified and closed by user #{UserId} at {ClosedAt}",
                snag.Id, currentUserId, snag.ClosedAt);

            return snag.ToResponseDto();
        }

        // 7. Reopen snag — FR-20 (Project Manager of project or Admin only; status: Fixed -> Assigned; Reason mandatory)
        public async Task<SnagResponseDto> ReopenAsync(
            int id,
            ReopenSnagDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await reopenValidator.ValidateAndThrowAsync(dto);

            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            // 1. Verify project is not Completed
            await projectService.EnsureProjectNotCompletedAsync(snag.ProjectId);

            // 2. Permissions check: Project Manager of project or Admin only
            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            var project = snag.Project ?? await projectRepository.GetByIdAsync(snag.ProjectId);
            if (!isAdmin && project?.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can reopen snags for this project.");
            }

            // 3. Table 5.2 State Machine Check: Must be in Fixed status
            if (snag.Status != SnagStatus.Fixed)
            {
                throw new BadRequestException($"Cannot reopen snag in status '{snag.Status}'. Snags can only be reopened from 'Fixed' status.");
            }

            // 4. Transition state: Fixed -> Assigned (Reason mandatory, preserve existing assignee)
            snag.ReopenReason = dto.Reason.Trim();
            snag.Status = SnagStatus.Assigned;

            await snagRepository.UpdateAsync(snag);

            // 5. Notification & Email Hook (Mohammad Malkawi connects INotificationService & IEmailService in Phase 4)
            logger.LogInformation("Snag #{SnagId} reopened by user #{UserId} with reason: '{Reason}'",
                snag.Id, currentUserId, snag.ReopenReason);

            return snag.ToResponseDto();
        }
    }
}
