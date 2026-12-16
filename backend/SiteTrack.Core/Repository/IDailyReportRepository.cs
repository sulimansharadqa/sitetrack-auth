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

        // Active projects where this user may submit daily reports.
        // Project Manager: projects they manage. Otherwise: projects they are a member of.
        Task<List<Project>> GetReportingProjectsAsync(
            int userId,
            bool isManager);

        // Reports this author wrote on the given date, as projectId -> reportId.
        Task<Dictionary<int, int>> GetReportIdsByProjectAsync(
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
