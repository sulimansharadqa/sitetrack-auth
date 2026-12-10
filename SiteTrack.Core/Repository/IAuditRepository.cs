using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Repository
{
    public interface IAuditRepository
    {
        // Creates and persists an audit log entry.
        Task AddAsync(AuditLog auditLog);

        // Gets audit logs with optional search, filters, and pagination.
        Task<PageResult<AuditLog>> GetAuditLogsAsync(
            AuditLogQueryParameters parameters);
    }
}