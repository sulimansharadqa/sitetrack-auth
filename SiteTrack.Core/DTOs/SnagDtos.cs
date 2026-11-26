using Microsoft.AspNetCore.Http;
using SiteTrack.Core.Enums;

namespace SiteTrack.Core.DTOs
{
    // FR-18: Any member logs a snag: title, location, severity, and photo (multipart/form-data)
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

    // FR-19: Assignee fixes the snag and uploads an after photo (multipart/form-data)
    public record MarkSnagFixedDto(
        IFormFile AfterPhoto
    );

    // FR-20: Manager verifies and closes, or reopens it with a reason
    public record ReopenSnagDto(
        string Reason
    );

    // Query filters for GET /api/projects/{projectId}/snags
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
