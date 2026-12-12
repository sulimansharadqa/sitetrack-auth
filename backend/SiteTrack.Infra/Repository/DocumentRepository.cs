using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;

namespace SiteTrack.Infra.Repository
{
    public class DocumentRepository(AppDbContext db) : IDocumentRepository
    {
        public async Task<List<ProjectDocument>> GetByProjectAsync(int projectId)
        {
            return await db.Documents
                .AsNoTracking()
                .Include(d => d.UploadedBy)
                .Where(d => d.ProjectId == projectId)
                .OrderBy(d => d.Category)
                .ThenBy(d => d.Name)
                .ThenByDescending(d => d.Version)
                .ToListAsync();
        }

        public async Task<int> GetMaxVersionAsync(int projectId, string fileName)
        {
            var trimmedName = fileName.Trim();

            // Case-insensitive comparison via PostgreSQL ILike
            var maxVersion = await db.Documents
                .Where(d => d.ProjectId == projectId && EF.Functions.ILike(d.Name, trimmedName))
                .Select(d => (int?)d.Version)
                .MaxAsync();

            return maxVersion ?? 0;
        }

        public async Task<ProjectDocument?> GetByIdAsync(int id)
        {
            return await db.Documents
                .Include(d => d.UploadedBy)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<ProjectDocument> CreateAsync(ProjectDocument document)
        {
            db.Documents.Add(document);
            await db.SaveChangesAsync();

            // Ensure UploadedBy is loaded for mapping
            if (document.UploadedBy is null)
            {
                await db.Entry(document).Reference(d => d.UploadedBy).LoadAsync();
            }

            return document;
        }
    }
}