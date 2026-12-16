using SiteTrack.Core.DTOs;

namespace SiteTrack.Core.Service
{
    public interface ISnagService
    {
        // FR-18: Retrieves all snags for a project (Members and Admin)
        Task<List<SnagResponseDto>> GetByProjectAsync(
            int projectId,
            SnagFilterDto? filters,
            int currentUserId,
            string currentUserRole);

        // Snags assigned to the signed-in user across all projects
        Task<List<SnagResponseDto>> GetMyAsync(int currentUserId);

        // Retrieves a single snag by id (Members and Admin)
        Task<SnagResponseDto> GetByIdAsync(
            int id,
            int currentUserId,
            string currentUserRole);

        // FR-18: Logs a new snag with required photo (Any project member or Admin)
        Task<SnagResponseDto> CreateAsync(
            int projectId,
            CreateSnagDto dto,
            int currentUserId,
            string currentUserRole);

        // FR-19: Assigns an Open snag to a project member with DueDate (Project Manager or Admin)
        Task<SnagResponseDto> AssignAsync(
            int id,
            AssignSnagDto dto,
            int currentUserId,
            string currentUserRole);

        // FR-19: Marks an Assigned snag as Fixed with required AfterPhoto (Assignee or Admin)
        Task<SnagResponseDto> MarkFixedAsync(
            int id,
            MarkSnagFixedDto dto,
            int currentUserId,
            string currentUserRole);

        // FR-20: Verifies a Fixed snag and Closes it permanently (Project Manager or Admin)
        Task<SnagResponseDto> VerifyAsync(
            int id,
            int currentUserId,
            string currentUserRole);

        // FR-20: Reopens a Fixed snag back to Assigned with required Reason (Project Manager or Admin)
        Task<SnagResponseDto> ReopenAsync(
            int id,
            ReopenSnagDto dto,
            int currentUserId,
            string currentUserRole);
    }
}
