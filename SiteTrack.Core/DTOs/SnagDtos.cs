using Microsoft.AspNetCore.Http;
using SiteTrack.Core.Enums;

namespace SiteTrack.Core.DTOs
{
    /// <summary>Multipart payload to log a new snag.</summary>
    /// <param name="Title">Short snag title (3-200 chars).</param>
    /// <param name="Location">Site location (e.g., Floor 3, room 302; 2-200 chars).</param>
    /// <param name="Severity">Accepted values: Minor, Major, Critical.</param>
    /// <param name="Photo">Required before-photo (.jpg, .jpeg, .png, .webp; &lt;= 2 MB).</param>
    public record CreateSnagDto(
        string Title,
        string Location,
        SnagSeverity Severity,
        IFormFile Photo
    );

    // FR-19: Manager assigns the snag to a member with a due date
    public record AssignSnagDto(
        int AssignedToId,
        DateTime DueDate
    );

    /// <summary>Multipart payload to mark an assigned snag as fixed.</summary>
    /// <param name="AfterPhoto">Required after-photo (.jpg, .jpeg, .png, .webp; &lt;= 2 MB).</param>
    public record MarkSnagFixedDto(
        IFormFile AfterPhoto
    );

    // FR-20: Manager verifies and closes, or reopens it with a reason
    public record ReopenSnagDto(
        string Reason
    );

    /// <summary>Query filters for listing project snags.</summary>
    /// <param name="Status">Accepted values: Open, Assigned, Fixed, Closed.</param>
    /// <param name="Severity">Accepted values: Minor, Major, Critical.</param>
    /// <param name="AssignedToId">Filter by assigned user ID.</param>
    public record SnagFilterDto(
        SnagStatus? Status = null,
        SnagSeverity? Severity = null,
        int? AssignedToId = null
    );

    // Snag details response with related entity names
    public record SnagResponseDto(
        int Id,
        int ProjectId,
        string ProjectName,
        string Title,
        string Location,
        SnagSeverity Severity,
        SnagStatus Status,
        string PhotoUrl,
        string? AfterPhotoUrl,
        string? ReopenReason,
        DateTime? DueDate,
        DateTime? ClosedAt,
        DateTime CreatedAt,
        int ReportedById,
        string ReportedByName,
        int? AssignedToId,
        string? AssignedToName
    );
}
