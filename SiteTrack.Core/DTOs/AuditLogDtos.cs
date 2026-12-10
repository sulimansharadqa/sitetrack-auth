namespace SiteTrack.Core.DTOs
{
    // Query parameters for searching, filtering, and pagination.
    public record AuditLogQueryParameters(
        int Page = 1,
        int PageSize = 10,
        string? Search = null,
        int? UserId = null,
        string? Action = null,
        string? EntityName = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null
    );

    // Audit log details returned to the client.
    public record AuditLogResponseDto(
        int Id,
        int UserId,
        string UserName,
        string Action,
        string EntityName,
        int? EntityId,
        string? Details,
        DateTime Timestamp
    );
}