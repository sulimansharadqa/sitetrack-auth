using Microsoft.AspNetCore.Http;

namespace SiteTrack.Core.DTOs
{
    /// <summary>Multipart payload to upload a project document (auto-increments Version on matching file name).</summary>
    /// <param name="Category">Document category (e.g., Drawings, Permits, Contracts; max 100 chars).</param>
    /// <param name="File">Required file (.pdf, .jpg, .jpeg, .png, .webp; &lt;= 2 MB).</param>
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
