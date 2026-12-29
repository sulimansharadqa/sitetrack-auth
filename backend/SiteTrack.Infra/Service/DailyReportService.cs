using FluentValidation;
using SiteTrack.Core.Common;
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
        IProjectRepository projectRepository,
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
                    await projectMemberRepository.GetProjectManagerIdAsync(projectId);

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

            // Forms send line breaks as \r\n; count each one as a single character.
            dto = dto with
            {
                WorkDone = dto.WorkDone?.ReplaceLineEndings("\n")!,
                Problems = dto.Problems?.ReplaceLineEndings("\n")
            };

            // Validate the submitted report.
            await createValidator.ValidateAndThrowAsync(dto);

            var project = await projectRepository.GetByIdAsync(projectId);
            if (dto.ReportDate < DateOnly.FromDateTime(project!.StartDate))
                throw new BadRequestException("Report date cannot be before the project start date.");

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

        public async Task<List<TodayReportStatusDto>> GetMyTodayAsync(
    int currentUserId,
    string currentUserRole)
        {
            // Normalize the role name.
            var role = currentUserRole.Trim()
                .Replace(" ", "")
                .Replace("_", "");

            var isManager = string.Equals(
                role, "ProjectManager", StringComparison.OrdinalIgnoreCase);

            var isEngineer = string.Equals(
                role, "SiteEngineer", StringComparison.OrdinalIgnoreCase);

            // Admin and other roles cannot submit daily reports.
            if (!isManager && !isEngineer)
            {
                return [];
            }

            var projects = await dailyReportRepository.GetReportingProjectsAsync(
                currentUserId, isManager);

            var reportIds = await dailyReportRepository.GetReportIdsByProjectAsync(
                currentUserId, SiteTime.Today());

            return projects
                .Select(p => new TodayReportStatusDto(
                    p.Id,
                    p.Name,
                    reportIds.ContainsKey(p.Id),
                    reportIds.TryGetValue(p.Id, out var reportId)
                        ? (int?)reportId
                        : null))
                .ToList();
        }

        // Gets all daily reports for a project ordered newest first.
        public async Task<List<DailyReportResponseDto>> GetProjectTimelineAsync(
            int projectId,
            int currentUserId,
            string currentUserRole)
        {
            // Check whether the user can view reports for this project.
            await EnsureCanViewReportsAsync(
                projectId,
                currentUserId,
                currentUserRole);

            // Get the project reports from the repository.
            var reports = await dailyReportRepository
                .GetProjectTimelineAsync(projectId);

            // Map the reports to response DTOs.
            return reports
                .Select(report => report.ToResponseDto())
                .ToList();
        }

        // Gets a single daily report within the specified project.
        public async Task<DailyReportResponseDto> GetByIdAsync(
            int projectId,
            int reportId,
            int currentUserId,
            string currentUserRole)
        {
            // Check whether the user can view reports for this project.
            await EnsureCanViewReportsAsync(
                projectId,
                currentUserId,
                currentUserRole);

            // Get the requested report from the repository.
            var report = await dailyReportRepository
                .GetByIdAsync(projectId, reportId);

            if (report == null)
            {
                throw new NotFoundException("Daily report not found.");
            }

            // Map the report to a response DTO.
            return report.ToResponseDto();
        }

        // Checks whether the user is authorized to view project reports.
        private async Task EnsureCanViewReportsAsync(
            int projectId,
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

            // Normalize the user's role.
            var role = currentUserRole.Trim()
                .Replace(" ", "")
                .Replace("_", "");

            // Admin can view reports for all projects.
            if (string.Equals(
                role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Check whether the user is the project manager.
            if (string.Equals(
                role, "ProjectManager", StringComparison.OrdinalIgnoreCase))
            {
                var managerId =
                    await projectMemberRepository.GetProjectManagerIdAsync(projectId);

                if (managerId != currentUserId)
                {
                    throw new ForbiddenException(
                        "You are not allowed to view reports for this project.");
                }

                return;
            }

            // Check whether the site engineer is a member of the project.
            if (string.Equals(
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

                return;
            }

            // Reject users with unsupported roles.
            throw new ForbiddenException(
                "Your role is not allowed to view daily reports.");
        }
    }
}
