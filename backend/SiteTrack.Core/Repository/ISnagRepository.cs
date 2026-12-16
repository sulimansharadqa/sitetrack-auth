using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Repository
{
    public interface ISnagRepository
    {
        // Retrieves snags for a project with optional filters, ordered by newest first
        Task<List<Snag>> GetByProjectAsync(int projectId, SnagFilterDto? filters = null);

        // Snags assigned to this user that still need fixing, soonest due date first
        Task<List<Snag>> GetAssignedToAsync(int userId);

        // Single snag lookup with Project, ReportedBy, and AssignedTo navigation properties loaded
        Task<Snag?> GetByIdAsync(int id);

        // Persists a newly logged snag
        Task<Snag> CreateAsync(Snag snag);

        // Updates an existing snag entity
        Task UpdateAsync(Snag snag);
    }
}
