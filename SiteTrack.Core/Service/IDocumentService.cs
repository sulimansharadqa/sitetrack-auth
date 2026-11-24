using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Service
{
    public interface IDocumentService
    {
        // Retrieves all documents for project members and Admin (403 for non-members)
        Task<List<DocumentResponseDto>> GetByProjectAsync(
            int projectId,
            int currentUserId,
            string currentUserRole);

        // Uploads a document, increments Version (Version = maxVersion + 1), and stores unique physical file
        Task<DocumentResponseDto> UploadAsync(
            int projectId,
            UploadDocumentDto dto,
            int currentUserId,
            string currentUserRole);
    }
}