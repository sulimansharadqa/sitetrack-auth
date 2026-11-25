using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Repository
{
    public interface IProjectMemberRepository
    {
        // Check if the project exists.
        Task<bool> ProjectExistsAsync(int projectId);

        // Check if the project is completed.
        Task<bool> IsProjectCompletedAsync(int projectId);

        // Check if the user exists.
        Task<bool> UserExistsAsync(int userId);

        // Check if the user is already a project member.
        Task<bool> IsMemberAsync(int projectId, int userId);

        // Add a new project member.
        Task AddAsync(ProjectMember projectMember);

        // Remove a project member.
        Task<bool> RemoveAsync(int projectId, int userId);

        // Get all members of a project.
        Task<List<ProjectMember>> GetProjectMembersAsync(int projectId);

        // Get the project manager's user ID.
        Task<int?> GetProjectManagerIdAsync(int projectId);
    }
}