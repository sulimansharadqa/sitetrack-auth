
using SiteTrack.Core.Repository;
using SiteTrack.Core.Entities;
using SiteTrack.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace SiteTrack.Infra.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        // Checks whether a user with the specified email already exists.
        // Used to prevent duplicate email registrations.
        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _context.Users
                .AnyAsync(u => u.Email == email);
        }

        // Checks whether the specified role exists in the Roles table.
        // Ensures that a user cannot be assigned to an invalid role.
        public async Task<bool> RoleExistsAsync(int roleId)
        {
            return await _context.Roles
                .AnyAsync(r => r.Id == roleId);
        }

        // Adds a new user entity to the Entity Framework Change Tracker.
        // The changes are not persisted until SaveChangesAsync is called.
        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
        }

        // Persists all pending changes to the database.
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        // Retrieves all users along with their associated roles.
        // Include is used to eagerly load the Role navigation property.
        public async Task<List<User>> GetAllAsync()
        {
            return await _context.Users
                .Include(u => u.Role)
                .ToListAsync();
        }

        // Retrieves a specific user by ID, including the associated role.
        // Returns null if no matching user is found.
        public async Task<User?> GetByIdWithRoleAsync(int userId)
        {
            return await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == userId);
        }
    }
}
