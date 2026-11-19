using SiteTrack.Core.Entities;

namespace SiteTrack.Core.Repository
{
    public interface IUserRepository
    {
        Task<bool> EmailExistsAsync(string email);

        Task<bool> RoleExistsAsync(int roleId);

        Task AddAsync(User user);

        Task SaveChangesAsync();

        Task<List<User>> GetAllAsync();

        Task<User?> GetByIdWithRoleAsync(int userId);

        Task<List<User>> SearchAsync(string searchTerm);

        Task<bool> EmailExistsForOtherUserAsync(string email, int userId);
        Task<User?> GetByIdAsync(int userId);

        Task UpdateAsync(User user);

    }
}