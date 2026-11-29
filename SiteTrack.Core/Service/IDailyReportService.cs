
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
    }
}
