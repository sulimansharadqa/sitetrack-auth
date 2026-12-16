
using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Service
{
    public interface IDailyReportService
    {
        Task<DailyReportResponseDto> CreateAsync(
            int projectId,
            CreateDailyReportDto dto,
            int currentUserId,
            string currentUserRole);

        // Which of my projects still need today's report (Site Engineer, Project Manager).
        Task<List<TodayReportStatusDto>> GetMyTodayAsync(
            int currentUserId,
            string currentUserRole);

        Task<List<DailyReportResponseDto>> GetProjectTimelineAsync(
            int projectId,
            int currentUserId,
            string currentUserRole);

        Task<DailyReportResponseDto> GetByIdAsync(
            int projectId,
            int reportId,
            int currentUserId,
            string currentUserRole);
    }
}
