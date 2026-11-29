
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Mappings
{
    public static class DailyReportMapping
    {
        // Maps CreateDailyReportDto -> DailyReport entity.
        public static DailyReport ToEntity(
            this CreateDailyReportDto dto,
            int projectId,
            int authorId,
            List<string> photoUrls)
        {
            return new DailyReport
            {
                ProjectId = projectId,
                AuthorId = authorId,
                ReportDate = dto.ReportDate,
                Weather = dto.Weather.Trim(),
                WorkersCount = dto.WorkersCount,
                WorkDone = dto.WorkDone.Trim(),
                Problems = dto.Problems?.Trim(),
                PhotoUrls = photoUrls,
                CreatedAt = DateTime.UtcNow
            };
        }

        // Maps DailyReport entity -> DailyReportResponseDto.
        public static DailyReportResponseDto ToResponseDto(
            this DailyReport report)
        {
            return new DailyReportResponseDto(
                Id: report.Id,
                ProjectId: report.ProjectId,
                ProjectName: report.Project?.Name ?? string.Empty,
                AuthorId: report.AuthorId,
                AuthorName: report.Author?.FullName ?? string.Empty,
                AuthorPhotoUrl: report.Author?.PhotoUrl,
                ReportDate: report.ReportDate,
                Weather: report.Weather,
                WorkersCount: report.WorkersCount,
                WorkDone: report.WorkDone,
                Problems: report.Problems,
                PhotoUrls: report.PhotoUrls,
                CreatedAt: report.CreatedAt
            );
        }
    }
}
