namespace SiteTrack.Core.DTOs
{
    /// <summary>Query parameters for filtering and paginating audit logs.</summary>
    /// <param name="Page">1-based page number (default 1).</param>
    /// <param name="PageSize">Items per page (1-50, default 10).</param>
    /// <param name="Search">Search across user name, action, entity name, or details.</param>
    /// <param name="UserId">Filter by actor user ID.</param>
    /// <param name="Action">Filter by action (e.g., Role Changed, Account Deactivated, Project Created, Task Approved).</param>
    /// <param name="EntityName">Filter by entity name (e.g., User, Project, Task, Snag).</param>
    /// <param name="FromDate">Start date/time (UTC ISO-8601 or YYYY-MM-DD).</param>
    /// <param name="ToDate">End date/time (UTC ISO-8601 or YYYY-MM-DD).</param>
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