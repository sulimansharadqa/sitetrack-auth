namespace SiteTrack.Core.DTOs
{
    // Comment content provided by the user.
    public record CreateTaskCommentDto(
        string Text
    );

    // Updated comment content.
    public record UpdateTaskCommentDto(
        string Text
    );

    // Comment details returned to the client.
    public record TaskCommentResponseDto(
        int Id,
        int TaskId,
        int AuthorId,
        string AuthorName,
        string? AuthorPhotoUrl,
        string Text,
        DateTime CreatedAt,
        DateTime? UpdatedAt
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
}