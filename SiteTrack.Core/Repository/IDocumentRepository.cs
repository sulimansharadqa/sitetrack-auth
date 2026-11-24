using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Repository
{
    public interface IDocumentRepository
    {
        // Returns all documents for a project grouped/sorted by category, name, and version descending
        Task<List<ProjectDocument>> GetByProjectAsync(int projectId);

        // Queries the maximum version number for (ProjectId, Name) using case-insensitive comparison
        // Returns 0 if no file with this name exists for this project
        Task<int> GetMaxVersionAsync(int projectId, string fileName);
        
        // Single document lookup by primary key
        Task<ProjectDocument?> GetByIdAsync(int id);
        
        // Adds new document record to database
        Task<ProjectDocument> CreateAsync(ProjectDocument document);
    }
}
