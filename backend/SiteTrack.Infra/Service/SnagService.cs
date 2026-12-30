
using FluentValidation;
using Microsoft.Extensions.Logging;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using System.Net;

namespace SiteTrack.Infra.Service
{
    public class SnagService(
        ISnagRepository snagRepository,
        IProjectRepository projectRepository,
        IProjectService projectService,
        IUserRepository userRepository,
        IFileStorageService fileStorageService,
        INotificationService notificationService,
        IEmailService emailService,
        IValidator<CreateSnagDto> createValidator,
        IValidator<AssignSnagDto> assignValidator,
        IValidator<MarkSnagFixedDto> markFixedValidator,
        IValidator<ReopenSnagDto> reopenValidator,
        ILogger<SnagService> logger,
        IAuditService auditService) : ISnagService
    {
        // GET /api/projects/{projectId}/snags
        public async Task<List<SnagResponseDto>> GetByProjectAsync(
            int projectId,
            SnagFilterDto? filters,
            int currentUserId,
            string currentUserRole)
        {
            await projectService.EnsureMemberOrAdminAsync(projectId, currentUserId, currentUserRole);

            var snags = await snagRepository.GetByProjectAsync(projectId, filters);
            return snags.Select(s => s.ToResponseDto()).ToList();
        }

        // GET /api/snags/my
        public async Task<List<SnagResponseDto>> GetMyAsync(int currentUserId)
        {
            var snags = await snagRepository.GetAssignedToAsync(currentUserId);
            return snags.Select(s => s.ToResponseDto()).ToList();
        }

        // GET /api/snags/{id}
        public async Task<SnagResponseDto> GetByIdAsync(
            int id,
            int currentUserId,
            string currentUserRole)
        {
            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            await projectService.EnsureMemberOrAdminAsync(snag.ProjectId, currentUserId, currentUserRole);

            return snag.ToResponseDto();
        }

        // Log a snag — FR-18
        public async Task<SnagResponseDto> CreateAsync(
            int projectId,
            CreateSnagDto dto,
            int currentUserId,
            string currentUserRole)
        {
            await projectService.EnsureMemberOrAdminAsync(projectId, currentUserId, currentUserRole);
            await projectService.EnsureProjectNotCompletedAsync(projectId);
            await createValidator.ValidateAndThrowAsync(dto);

            await using var stream = dto.Photo.OpenReadStream();
            var photoUrl = await fileStorageService.SaveFileAsync(
                stream,
                dto.Photo.FileName,
                dto.Photo.Length,
                "snags");

            try
            {
                var snag = dto.ToEntity(projectId, currentUserId, photoUrl);
                var created = await snagRepository.CreateAsync(snag);

                logger.LogInformation(
                    "Snag #{SnagId} logged in project #{ProjectId} by user #{UserId}",
                    created.Id, projectId, currentUserId);

                return created.ToResponseDto();
            }
            catch
            {
                fileStorageService.DeleteFile(photoUrl);
                throw;
            }
        }

        // Assign snag — FR-19
        public async Task<SnagResponseDto> AssignAsync(
            int id,
            AssignSnagDto dto,
            int currentUserId,
            string currentUserRole)
        {
            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            var project = snag.Project ?? await projectRepository.GetByIdAsync(snag.ProjectId);

            if (!isAdmin && project?.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can assign snags for this project.");
            }

            await projectService.EnsureProjectNotCompletedAsync(snag.ProjectId);

            if (snag.Status != SnagStatus.Open)
            {
                throw new BadRequestException(
                    $"Cannot assign snag in status '{snag.Status}'. Snags can only be assigned from 'Open' status.");
            }

            await assignValidator.ValidateAndThrowAsync(dto);

            var assignee = await userRepository.GetByIdAsync(dto.AssignedToId);
            if (assignee is null || !assignee.IsActive)
            {
                throw new BadRequestException("The assigned user account does not exist or is inactive.");
            }

            var isAssigneeMember = await projectRepository.IsUserMemberOrManagerAsync(
                snag.ProjectId, dto.AssignedToId);

            if (!isAssigneeMember)
            {
                throw new BadRequestException("The assignee must be an assigned member of this project.");
            }

            snag.AssignedToId = dto.AssignedToId;
            snag.DueDate = SnagMapping.EnsureUtc(dto.DueDate);
            snag.Status = SnagStatus.Assigned;

            await snagRepository.UpdateAsync(snag);

            await notificationService.CreateAsync(
                dto.AssignedToId,
                "Snag Assigned",
                $"You have been assigned to snag '{snag.Title}' at '{snag.Location}'.",
                $"/projects/{snag.ProjectId}/snags/{snag.Id}");

            await emailService.SendEmailAsync(
                assignee.Email,
                "SiteTrack: Snag Assigned",
                $"<p>You have been assigned to snag <strong>{WebUtility.HtmlEncode(snag.Title)}</strong> at <strong>{WebUtility.HtmlEncode(snag.Location)}</strong>.</p>");


            logger.LogInformation(
                "Snag #{SnagId} assigned to user #{AssigneeId} with DueDate {DueDate}",
                snag.Id, dto.AssignedToId, snag.DueDate);

            return snag.ToResponseDto();
        }

        // Mark snag fixed — FR-19
        public async Task<SnagResponseDto> MarkFixedAsync(
            int id,
            MarkSnagFixedDto dto,
            int currentUserId,
            string currentUserRole)
        {
            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            await projectService.EnsureMemberOrAdminAsync(snag.ProjectId, currentUserId, currentUserRole);

            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            if (!isAdmin && snag.AssignedToId != currentUserId)
            {
                throw new ForbiddenException("Only the assigned engineer or an Admin can mark this snag as fixed.");
            }

            await projectService.EnsureProjectNotCompletedAsync(snag.ProjectId);

            if (snag.Status != SnagStatus.Assigned)
            {
                throw new BadRequestException(
                    $"Cannot mark snag as fixed from status '{snag.Status}'. Snag must be in 'Assigned' status.");
            }

            await markFixedValidator.ValidateAndThrowAsync(dto);

            var oldAfterPhotoUrl = snag.AfterPhotoUrl;

            await using var stream = dto.AfterPhoto.OpenReadStream();
            var afterPhotoUrl = await fileStorageService.SaveFileAsync(
                stream,
                dto.AfterPhoto.FileName,
                dto.AfterPhoto.Length,
                "snags");

            try
            {
                snag.AfterPhotoUrl = afterPhotoUrl;
                snag.Status = SnagStatus.Fixed;

                await snagRepository.UpdateAsync(snag);
            }
            catch
            {
                fileStorageService.DeleteFile(afterPhotoUrl);
                throw;
            }

            if (!string.IsNullOrEmpty(oldAfterPhotoUrl) &&
                !string.Equals(oldAfterPhotoUrl, afterPhotoUrl, StringComparison.OrdinalIgnoreCase))
            {
                fileStorageService.DeleteFile(oldAfterPhotoUrl);
            }

            logger.LogInformation(
                "Snag #{SnagId} marked as fixed by user #{UserId}",
                snag.Id, currentUserId);

            return snag.ToResponseDto();
        }

        // Verify and close snag — FR-20
        public async Task<SnagResponseDto> VerifyAsync(
            int id,
            int currentUserId,
            string currentUserRole)
        {
            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            var project = snag.Project ?? await projectRepository.GetByIdAsync(snag.ProjectId);

            if (!isAdmin && project?.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can verify and close snags for this project.");
            }

            await projectService.EnsureProjectNotCompletedAsync(snag.ProjectId);

            if (snag.Status != SnagStatus.Fixed)
            {
                throw new BadRequestException(
                    $"Cannot verify snag in status '{snag.Status}'. Snags can only be verified from 'Fixed' status.");
            }

            snag.Status = SnagStatus.Closed;
            snag.ClosedAt = DateTime.UtcNow;

            await snagRepository.UpdateAsync(snag);

            await auditService.LogAsync(
                currentUserId,
                "Snag Verified",
                "Snag",
                id,
                $"Snag '{snag.Title}' was verified and closed.");

            logger.LogInformation(
                "Snag #{SnagId} verified and closed by user #{UserId} at {ClosedAt}",
                snag.Id, currentUserId, snag.ClosedAt);

            return snag.ToResponseDto();
        }

        // Reopen snag — FR-20
        public async Task<SnagResponseDto> ReopenAsync(
            int id,
            ReopenSnagDto dto,
            int currentUserId,
            string currentUserRole)
        {
            var snag = await snagRepository.GetByIdAsync(id)
                ?? throw new NotFoundException($"Snag with ID {id} was not found.");

            var isAdmin = string.Equals(currentUserRole, "Admin", StringComparison.OrdinalIgnoreCase);
            var project = snag.Project ?? await projectRepository.GetByIdAsync(snag.ProjectId);

            if (!isAdmin && project?.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Only the project manager or an Admin can reopen snags for this project.");
            }

            await projectService.EnsureProjectNotCompletedAsync(snag.ProjectId);
            await reopenValidator.ValidateAndThrowAsync(dto);

            if (snag.Status != SnagStatus.Fixed)
            {
                throw new BadRequestException(
                    $"Cannot reopen snag in status '{snag.Status}'. Snags can only be reopened from 'Fixed' status.");
            }

            snag.ReopenReason = dto.Reason.Trim();
            snag.Status = SnagStatus.Assigned;

            await snagRepository.UpdateAsync(snag);

            await auditService.LogAsync(
                currentUserId,
                "Snag Reopened",
                "Snag",
                id,
                $"Snag '{snag.Title}' was reopened. Reason: {snag.ReopenReason}");

            if (snag.AssignedToId.HasValue)
            {
                await notificationService.CreateAsync(
                    snag.AssignedToId.Value,
                    "Snag Reopened",
                    $"Snag '{snag.Title}' was reopened: {snag.ReopenReason}",
                    $"/projects/{snag.ProjectId}/snags/{snag.Id}");

                var assignee = snag.AssignedTo ?? await userRepository.GetByIdAsync(snag.AssignedToId.Value);
                if (!string.IsNullOrWhiteSpace(assignee?.Email))
                {
                    await emailService.SendEmailAsync(
                        assignee.Email,
                        "SiteTrack: Snag Reopened",
                        $"<p>Snag <strong>{WebUtility.HtmlEncode(snag.Title)}</strong> was reopened.</p><p>Reason: {WebUtility.HtmlEncode(snag.ReopenReason)}</p>");

                }
            }

            logger.LogInformation(
                "Snag #{SnagId} reopened by user #{UserId} with reason: '{Reason}'",
                snag.Id, currentUserId, snag.ReopenReason);

            return snag.ToResponseDto();
        }
    }
}
