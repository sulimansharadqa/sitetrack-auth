using SiteTrack.Core.DTOs;
using System.Threading.Tasks;

namespace SiteTrack.Core.Service
{
    public interface IDashboardService
    {
        Task<DashboardKpisDto> GetKpisAsync(int userId, string role);
    }
}
