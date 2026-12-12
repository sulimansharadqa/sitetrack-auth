using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Mappings
{
    public static class AuditLogMapping
    {
        // Maps an AuditLog entity to its response DTO.
        public static AuditLogResponseDto ToResponseDto(this AuditLog auditLog)
        {
            return new AuditLogResponseDto(
                auditLog.Id,
                auditLog.UserId,
                auditLog.User?.FullName ?? string.Empty,
                auditLog.Action,
                auditLog.EntityName,
                auditLog.EntityId,
                auditLog.Details,
                auditLog.Timestamp
            );
        }
    }
}