
using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Repository
{
    public interface IDailyReportRepository
    {
        // Check if the author already submitted a report
        // for this project and date.
        Task<bool> ExistsAsync(
            int projectId,
            int authorId,
            DateOnly reportDate);

        // Get project reports ordered newest first.
        Task<List<DailyReport>> GetProjectTimelineAsync(
            int projectId);

        // Get a single report within the specified project.
        Task<DailyReport?> GetByIdAsync(
            int projectId,
            int reportId);

        // Create and persist a daily report.
        Task<DailyReport> CreateAsync(
            DailyReport dailyReport);
    }
}
