using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;

namespace SiteTrack.Infra.Repository
{
    public class ProjectMemberRepository : IProjectMemberRepository
    {
        private readonly AppDbContext _context;

        public ProjectMemberRepository(AppDbContext context)
        {
            _context = context;
        }

        // Check if the project exists.
        public async Task<bool> ProjectExistsAsync(int projectId)
        {
            return await _context.Projects
                .AnyAsync(p => p.Id == projectId);
        }

        // Check if the project is completed.
        public async Task<bool> IsProjectCompletedAsync(int projectId)
        {
            return await _context.Projects
                .AnyAsync(p => p.Id == projectId && p.Status == ProjectStatus.Completed);
        }

        // Check if the user exists.
        public async Task<bool> UserExistsAsync(int userId)
        {
            return await _context.Users
                .AnyAsync(u => u.Id == userId);
        }

        // Check if the user is already a project member.
        public async Task<bool> IsMemberAsync(int projectId, int userId)
        {
            return await _context.ProjectMembers
                .AnyAsync(pm =>
                    pm.ProjectId == projectId &&
                    pm.UserId == userId);
        }

        // Add a new project member.
        public async Task AddAsync(ProjectMember projectMember)
        {
            await _context.ProjectMembers.AddAsync(projectMember);
            await _context.SaveChangesAsync();
        }

        // Remove a project member.
        public async Task<bool> RemoveAsync(int projectId, int userId)
        {
            var projectMember = await _context.ProjectMembers
                .FirstOrDefaultAsync(pm =>
                    pm.ProjectId == projectId &&
                    pm.UserId == userId);

            if (projectMember == null)
                return false;

            _context.ProjectMembers.Remove(projectMember);
            await _context.SaveChangesAsync();

            return true;
        }

        // Get all members of a project.
        public async Task<List<ProjectMember>> GetProjectMembersAsync(int projectId)
        {
            return await _context.ProjectMembers
                .Include(pm => pm.User)
                .Where(pm => pm.ProjectId == projectId)
                .ToListAsync();
        }

        // Get the project manager's user ID.
        public async Task<int?> GetProjectManagerIdAsync(int projectId)
        {
            return await _context.Projects
                .Where(p => p.Id == projectId)
                .Select(p => (int?)p.ManagerId)
                .FirstOrDefaultAsync();
        }
    }
}