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
}