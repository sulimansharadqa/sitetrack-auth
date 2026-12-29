using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Mappings;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Infra.Repository
{
    public class ProjectRepository(AppDbContext db) : IProjectRepository
    {
        public async Task<PageResult<ProjectListItemDto>> GetPageAsync(ProjectQueryParameters parameters, int currentUserId, string userRole)
        {
            var query = db.Projects
                .AsNoTracking()
                .Include(p => p.Manager)
                .Include(p => p.Tasks)
                .AsQueryable();

            // 1. Role Scoped Query
            // - Admin: sees all projects
            // - ProjectManager: sees own projects (ManagerId == currentUserId or member)
            // - SiteEngineer: sees member projects only

            if (string.Equals(userRole, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                // Admin sees all projects (no filter)
            }
            else if (string.Equals(userRole, "Project Manager", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(userRole, "ProjectManager", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(p =>
                    p.ManagerId == currentUserId ||
                    p.Members.Any(m => m.UserId == currentUserId));
            }
            else
            {
                // SiteEngineer: member projects only
                query = query.Where(p =>
                    p.Members.Any(m => m.UserId == currentUserId));
            }

            // 2. Search by Name or Code
            if (!string.IsNullOrWhiteSpace(parameters.Search))
            {
                var term = parameters.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
                var pattern = $"%{term}%";
                query = query.Where(p =>
                    EF.Functions.ILike(p.Name, pattern, "\\") ||
                    EF.Functions.ILike(p.Code, pattern, "\\"));
            }

            // 3. Filters: Status & ManagerId
            if (parameters.Status.HasValue)
            {
                query = query.Where(p => p.Status == parameters.Status.Value);
            }

            if (parameters.ManagerId.HasValue)
            {
                query = query.Where(p => p.ManagerId == parameters.ManagerId.Value);
            }

            // 4. Total Count before pagination
            var totalCount = await query.CountAsync();

            // 5. Sorting: by Progress (% of tasks Done) or PlannedEndDate (defualt)
            var sortBy = parameters.SortBy?.Trim().ToLowerInvariant();

            if (sortBy == "progress")
            {
                query = parameters.SortDesc ?
                    query.OrderByDescending(p => p.Tasks.Count == 0 ? 0.0 : (double)p.Tasks.Count(t => t.Status == TaskStatus.Done) / p.Tasks.Count)
                    .ThenByDescending(p => p.Id)
                    :
                    query.OrderBy(p => p.Tasks.Count == 0 ? 0.0 : (double)p.Tasks.Count(t => t.Status == TaskStatus.Done) / p.Tasks.Count)
                    .ThenBy(p => p.Id);
            }
            else
            {
                // Default sort: PlannedEndDate
                query = parameters.SortDesc ?
                    query.OrderByDescending(p => p.PlannedEndDate).ThenByDescending(p => p.Id)
                    :
                    query.OrderBy(p => p.PlannedEndDate).ThenBy(p => p.Id);
            }

            // 6. Server-Side Pagination
            int page = Math.Clamp(parameters.Page, 1, 1_000_000);
            int pageSize = parameters.PageSize < 1 ?
                10
                :
                (parameters.PageSize > 100 ?
                    100
                    :
                    parameters.PageSize);

            var pagedProjects = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // 7. Map to ProjectListItemDto using ProjectMapping extension method
            var items = pagedProjects.Select(p => p.ToListItemDto()).ToList();

            return new PageResult<ProjectListItemDto>(items, page, pageSize, totalCount);
        }

        public async Task<Project?> GetByIdAsync(int id)
        {
            return await db.Projects
                .Include(p => p.Manager)
                .Include(p => p.Tasks)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Project?> GetByIdWithDetailsAsync(int id)
        {
            return await db.Projects
                .AsSplitQuery()
                .Include(p => p.Manager)
                .Include(p => p.Tasks)
                .Include(p => p.Members)
                    .ThenInclude(m => m.User)
                .Include(p => p.DailyReports)
                    .ThenInclude(r => r.Author)
                .Include(p => p.Snags)
                    .ThenInclude(s => s.AssignedTo)
                .FirstOrDefaultAsync(p => p.Id == id);

        }

        public async Task<bool> CodeExistsAsync(string code, int? excludeProjectId = null)
        {
            var normalizedCode = code.Trim().ToLower();

            return await db.Projects.AnyAsync(p => p.Code.ToLower() == normalizedCode && (!excludeProjectId.HasValue || p.Id != excludeProjectId.Value));
        }

        public async Task<bool> IsUserMemberOrManagerAsync(int projectId, int userId)
        {
            return await db.Projects.AnyAsync(p =>
            p.Id == projectId &&
            (p.ManagerId == userId || p.Members.Any(m => m.UserId == userId)));
        }

        public async Task<Project> CreateAsync(Project project)
        {
            db.Projects.Add(project);
            await db.SaveChangesAsync();

            await db.Entry(project).Reference(p => p.Manager).LoadAsync();
            return project;
        }

        public async Task UpdateAsync(Project project)
        {
            await db.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var project = await db.Projects.FindAsync(id);
            if (project is null) return false;

            db.Projects.Remove(project);
            await db.SaveChangesAsync();
            return true;
        }
    }
}
