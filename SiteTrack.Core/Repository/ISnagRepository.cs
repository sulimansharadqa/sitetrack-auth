using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SiteTrack.Core.Repository
{
    public interface ISnagRepository
    {
        // Retrieves snags for a project with optional filters, ordered by newest first
        Task<List<Snag>> GetByProjectAsync(int projectId, SnagFilterDto? filters = null);

        // Single snag lookup with Project, ReportedBy, and AssignedTo navigation properties loaded
        Task<Snag?> GetByIdAsync(int id);

        // Persists a newly logged snag
        Task<Snag> CreateAsync(Snag snag);

        // Updates an existing snag entity
        Task UpdateAsync(Snag snag);
    }
}
