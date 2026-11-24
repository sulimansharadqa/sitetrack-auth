using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Services
{
    public interface IProjectMemberService
    {
        // Add a user to a project.
        Task AddMemberAsync(
            int projectId,
            int userId,
            string projectRole,
            int requesterId);

        // Remove a user from a project.
        Task<bool> RemoveMemberAsync(
            int projectId,
            int userId,
            int requesterId);

        // Get all members of a project.
        Task<List<ProjectMemberResponseDto>> GetProjectMembersAsync(
            int projectId,
            int requesterId);
    }
}