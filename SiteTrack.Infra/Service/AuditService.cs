
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;

namespace SiteTrack.Infra.Service
{
    public class AuditService(IAuditRepository auditRepository) : IAuditService
    {
        // Creates an audit log entry.
        public async Task LogAsync(
            int userId,
            string action,
            string entityName,
            int? entityId = null,
            string? details = null)
        {
            var safeAction = action.Trim();

            if (safeAction.Length > 100)
                safeAction = safeAction[..100];

            var safeEntityName = entityName.Trim();

            if (safeEntityName.Length > 100)
                safeEntityName = safeEntityName[..100];

            var trimmedDetails = string.IsNullOrWhiteSpace(details)
                ? null
                : details.Trim();

            var safeDetails = trimmedDetails is { Length: > 2000 }
                ? trimmedDetails[..2000]
                : trimmedDetails;

            var auditLog = new AuditLog
            {
                UserId = userId,
                Action = safeAction,
                EntityName = safeEntityName,
                EntityId = entityId,
                Details = safeDetails,
                Timestamp = DateTime.UtcNow
            };

            await auditRepository.AddAsync(auditLog);
        }

        // Gets audit logs and maps them to response DTOs.
        public async Task<PageResult<AuditLogResponseDto>> GetAuditLogsAsync(
            AuditLogQueryParameters parameters)
        {
            var result = await auditRepository.GetAuditLogsAsync(parameters);

            var items = result.Items
                .Select(a => a.ToResponseDto())
                .ToList();

            return new PageResult<AuditLogResponseDto>(
                items,
                result.Page,
                result.PageSize,
                result.TotalCount);
        }
    }
}
