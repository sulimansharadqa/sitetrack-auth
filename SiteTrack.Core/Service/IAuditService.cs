using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Service
{
    public interface IAuditService
    {
        Task LogAsync(
            int userId,
            string action,
            string entityName,
            int? entityId = null,
            string? details = null);

        Task<PageResult<AuditLogResponseDto>> GetAuditLogsAsync(
            AuditLogQueryParameters parameters);
    }
}