using Microsoft.AspNetCore.Http;

namespace SiteTrack.Core.DTOs
{
    // Multipart form input for document upload
    public record UploadDocumentDto(
        string Category,
        IFormFile File
    );

    // Response DTO with versioning & uploader details
    public record DocumentResponseDto(
        int Id,
        int ProjectId,
        string Name,
        string Category,
        string FileUrl,
        int Version,
        string UploadedByName,
        DateTime UploadedAt
    );
}
