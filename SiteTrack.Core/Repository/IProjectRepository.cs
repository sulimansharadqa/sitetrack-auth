using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Repository
{
    public interface IProjectRepository
    {
        // Role scoped server-side pagination, search, filtering, and sorting
        Task<PageResult<ProjectListItemDto>> GetPageAsync(ProjectQueryParameters parameters, int currentUserId, string userRole);

        //basic lookup (includes Manager and Tasks for list mapping & status checks)
        Task<Project?> GetByIdAsync(int id);

        //Full project overview lookup (includes Manager, Tasks, Members+User, DailyReports+Author, Snags+AssignedTo)
        Task<Project?> GetByIdWithDetailsAsync(int id);

        // Checks if a project Code already exists (for 409 Conflict validation in ProjectService)
        Task<bool> CodeExistsAsync(string code, int? excludeProjectId = null);

        // Checks whether a user is the project's Manager or an assigned ProjectMember
        Task<bool> IsUserMemberOrManagerAsync(int projectId, int userId);

        // CRUD operations
        Task<Project> CreateAsync(Project project);
        Task UpdateAsync(Project project);
        Task<bool> DeleteAsync(int id);
    }
}
