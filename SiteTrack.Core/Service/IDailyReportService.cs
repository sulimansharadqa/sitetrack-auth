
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
