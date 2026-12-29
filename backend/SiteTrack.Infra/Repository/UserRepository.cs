
using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;
using SiteTrack.Core.Enums;

namespace SiteTrack.Infra.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        public Task<bool> ManagesOpenProjectAsync(int userId) =>
    _context.Projects.AnyAsync(p =>
        p.ManagerId == userId &&
        p.Status != ProjectStatus.Completed);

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



        // Returns all roles ordered by id (used by the role picker).
        public async Task<List<Role>> GetRolesAsync()
        {
            return await _context.Roles
                .AsNoTracking()
                .OrderBy(r => r.Id)
                .ToListAsync();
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

        public async Task<List<User>> SearchAsync(string searchTerm)
        {
            return await _context.Users
                .Include(u => u.Role)
                .Where(u =>
                    EF.Functions.ILike(u.FullName, $"%{searchTerm}%") ||
                    EF.Functions.ILike(u.Email, $"%{searchTerm}%"))
                .OrderBy(u => u.FullName)
                .ToListAsync();
        }


        public async Task<List<User>> LookupActiveAsync(string? search, string? roleName)
        {
            var query = _context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Where(u => u.IsActive);

            if (!string.IsNullOrWhiteSpace(roleName))
            {
                query = query.Where(u => u.Role.Name == roleName);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u =>
                    EF.Functions.ILike(u.FullName, $"%{search}%") ||
                    EF.Functions.ILike(u.Email, $"%{search}%"));
            }

            return await query
                .OrderBy(u => u.FullName)
                .Take(50)
                .ToListAsync();
        }



        // Checks whether the email is already used by another user.
        // Excludes the current user from the check.
        public async Task<bool> EmailExistsForOtherUserAsync(string email, int userId)
        {
            return await _context.Users
                .AnyAsync(u => u.Email == email && u.Id != userId);
        }


        // Retrieves a user by ID.
        // Returns null if the user does not exist.
        public async Task<User?> GetByIdAsync(int userId)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);
        }




        // Updates an existing user and saves the changes to the database.
        public async Task UpdateAsync(User user)
        {
            _context.Users.Update(user);

            await _context.SaveChangesAsync();
        }

        // Deactivates an existing user account.
        // Activates or deactivates a user account.
        public async Task<bool> SetUserActiveStatusAsync(
            int userId,
            bool isActive)
        {
            // Find the user by ID.
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            // Return false if the user does not exist.
            if (user == null)
            {
                return false;
            }

            // Update the user's active status.
            user.IsActive = isActive;

            // Save the changes to the database.
            await _context.SaveChangesAsync();

            return true;
        }









    }
}
