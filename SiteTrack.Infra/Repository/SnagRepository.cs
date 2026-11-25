using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SiteTrack.Infra.Repository
{
    public class SnagRepository(AppDbContext db) : ISnagRepository
    {
        public async Task<List<Snag>> GetByProjectAsync(int projectId, SnagFilterDto? filters = null)
        {
            var query = db.Snags
                .AsNoTracking()
                .Include(s => s.Project)
                .Include(s => s.ReportedBy)
                .Include(s => s.AssignedTo)
                .Where(s => s.ProjectId == projectId);

            if (filters != null)
            {
                if (filters.Status.HasValue)
                    query = query.Where(s => s.Status == filters.Status.Value);

                if (filters.Severity.HasValue)
                    query = query.Where(s => s.Severity == filters.Severity.Value);

                if (filters.AssignedToId.HasValue)
                    query = query.Where(s => s.AssignedToId == filters.AssignedToId.Value);
            }

            return await query
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .ToListAsync();
        }

        public async Task<Snag?> GetByIdAsync(int id)
        {
            return await db.Snags
                .Include(s => s.Project)
                .Include(s => s.ReportedBy)
                .Include(s => s.AssignedTo)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<Snag> CreateAsync(Snag snag)
        {
            db.Snags.Add(snag);
            await db.SaveChangesAsync();

            await db.Entry(snag).Reference(s => s.Project).LoadAsync();
            await db.Entry(snag).Reference(s => s.ReportedBy).LoadAsync();

            return snag;
        }

        public async Task UpdateAsync(Snag snag)
        {
            await db.SaveChangesAsync();

            if (snag.AssignedToId.HasValue && (snag.AssignedTo == null || snag.AssignedTo.Id != snag.AssignedToId.Value))
            {
                await db.Entry(snag).Reference(s => s.AssignedTo).LoadAsync();
            }
        }
    }
}
