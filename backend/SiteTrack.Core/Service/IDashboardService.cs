using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Service
{
    public interface IDashboardService
    {
        Task<DashboardKpisDto> GetKpisAsync(int userId, string role);
        Task<DashboardChartsDto> GetChartsAsync(int userId, string role);
    }
}
