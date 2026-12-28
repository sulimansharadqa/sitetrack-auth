using SiteTrack.Core.Enums;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Core.DTOs
{
    // Comment content provided by the user.
    public record CreateTaskCommentDto(
        string Text
    );

    // Updated comment content.
    public record UpdateTaskCommentTextDto(
        string Text
    );

    // Comment response with author information.
    public record TaskCommentResponseDto(
        int Id,
        int TaskId,
        int AuthorId,
        string AuthorName,
        string? AuthorPhotoUrl,
        string Text,
        DateTime CreatedAt,
        DateTime? UpdatedAt,
        string? AuthorRole
    );

    // Parameters for querying task comments with optional filters and pagination.
    public record TaskCommentQueryParameters(
        int? ProjectId,
        int? TaskId,
        int? AuthorId,
        string? Search,
        int Page = 1,
        int PageSize = 10
    );

    // Response DTO for task comments displayed in the Admin dashboard.
    public record AdminTaskCommentResponseDto(
        int Id,
        int TaskId,
        string TaskTitle,
        int ProjectId,
        string ProjectName,
        int AuthorId,
        string AuthorName,
        string? AuthorPhotoUrl,
        string Text,
        DateTime CreatedAt,
        DateTime? UpdatedAt,
        string? AuthorRole,
        string ProjectCode,
        ProjectStatus? ProjectStatus,
        TaskStatus? TaskStatus,
        bool IsTaskOverdue
    );
}