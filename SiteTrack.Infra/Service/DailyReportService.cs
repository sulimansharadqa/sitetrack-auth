
using FluentValidation;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;

namespace SiteTrack.Infra.Service
{
    public class DailyReportService(
        IDailyReportRepository dailyReportRepository,
        IProjectMemberRepository projectMemberRepository,
        IProjectService projectService,
        IFileStorageService fileStorageService,
        IValidator<CreateDailyReportDto> createValidator)
        : IDailyReportService
    {
        private static readonly string[] AllowedImageExtensions =
        [
            ".jpg", ".jpeg", ".png", ".webp"
        ];

        public async Task<DailyReportResponseDto> CreateAsync(
            int projectId,
            CreateDailyReportDto dto,
            int currentUserId,
            string currentUserRole)
        {
            // Check that the project exists.
            var projectExists =
                await projectMemberRepository.ProjectExistsAsync(projectId);

            if (!projectExists)
            {
                throw new NotFoundException("Project not found.");
            }

            // Check the user's permission for this project.
            var role = currentUserRole.Trim()
                .Replace(" ", "")
                .Replace("_", "");

            if (string.Equals(
                role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenException(
                    "Admin is not allowed to submit daily reports.");
            }

            if (string.Equals(
                role, "ProjectManager", StringComparison.OrdinalIgnoreCase))
            {
                var managerId =
                    await projectMemberRepository.GetProjectManagerIdAsync(
                        projectId);

                if (managerId != currentUserId)
                {
                    throw new ForbiddenException(
                        "Only the project manager can submit reports for this project.");
                }
            }
            else if (string.Equals(
                role, "SiteEngineer", StringComparison.OrdinalIgnoreCase))
            {
                var isMember =
                    await projectMemberRepository.IsMemberAsync(
                        projectId, currentUserId);

                if (!isMember)
                {
                    throw new ForbiddenException(
                        "You are not a member of this project.");
                }
            }
            else
            {
                throw new ForbiddenException(
                    "Your role is not allowed to submit daily reports.");
            }

            // Completed projects are read-only.
            await projectService.EnsureProjectNotCompletedAsync(projectId);

            // Validate the submitted report.
            await createValidator.ValidateAndThrowAsync(dto);

            // Check for an existing report by this author on this date.
            var reportExists =
                await dailyReportRepository.ExistsAsync(
                    projectId,
                    currentUserId,
                    dto.ReportDate);

            if (reportExists)
            {
                throw new ConflictException(
                    "You have already submitted a report for this date.");
            }

            var savedPhotoUrls = new List<string>();

            try
            {
                // Save report photos.
                foreach (var photo in dto.Photos)
                {
                    await using var stream = photo.OpenReadStream();

                    var photoUrl = await fileStorageService.SaveFileAsync(
                        stream,
                        Path.GetFileName(photo.FileName),
                        photo.Length,
                        "daily-reports",
                        AllowedImageExtensions);

                    savedPhotoUrls.Add(photoUrl);
                }

                var dailyReport = dto.ToEntity(
                    projectId,
                    currentUserId,
                    savedPhotoUrls);

                var createdReport =
                    await dailyReportRepository.CreateAsync(dailyReport);

                return createdReport.ToResponseDto();
            }
            catch
            {
                // Remove uploaded photos if report creation fails.
                foreach (var photoUrl in savedPhotoUrls)
                {
                    fileStorageService.DeleteFile(photoUrl);
                }

                throw;
            }
        }
    }
}
