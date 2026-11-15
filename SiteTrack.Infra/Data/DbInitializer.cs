
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SiteTrack.Core.Entities;

namespace SiteTrack.Infra.Data
{
    public static class DbInitializer
    {
        public static async Task SeedRolesAsync(AppDbContext context)
        {
            string[] roles =
            {
                "Admin",
                "Project Manager",
                "Site Engineer"
            };

            foreach (var roleName in roles)
            {
                bool roleExists = await context.Roles
                    .AnyAsync(r => r.Name == roleName);

                if (!roleExists)
                {
                    context.Roles.Add(new Role
                    {
                        Name = roleName
                    });
                }
            }

            await context.SaveChangesAsync();
        }
        // Seed demo users with default password from User Secrets
        public static async Task SeedUsersAsync(
            AppDbContext context,
            IConfiguration configuration)
        {
            // Get demo password from User Secrets
            var password = configuration["SeedUsers:DefaultPassword"];

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Seed users password is not configured."
                );
            }

            // Get roles from database
            var roles = await context.Roles
                .ToDictionaryAsync(r => r.Name);

            // Demo users
            var users = new List<User>
    {
        new User
        {
            FullName = "System Admin",
            Email = "admin@sitetrack.demo",
            PhoneNumber = "0790000001",
            JobTitle = "System Administrator",
            RoleId = roles["Admin"].Id,

        },

        new User
        {
            FullName = "Manager One",
            Email = "manager1@sitetrack.demo",
            PhoneNumber = "0790000002",
            JobTitle = "Project Manager",
            RoleId = roles["Project Manager"].Id,

        },

        new User
        {
            FullName = "Manager Two",
            Email = "manager2@sitetrack.demo",
            PhoneNumber = "0790000003",
            JobTitle = "Project Manager",
            RoleId = roles["Project Manager"].Id,

        },

        new User
        {
            FullName = "Engineer One",
            Email = "engineer1@sitetrack.demo",
            PhoneNumber = "0790000004",
            JobTitle = "Site Engineer",
            RoleId = roles["Site Engineer"].Id,

        },

        new User
        {
            FullName = "Engineer Two",
            Email = "engineer2@sitetrack.demo",
            PhoneNumber = "0790000005",
            JobTitle = "Site Engineer",
            RoleId = roles["Site Engineer"].Id,

        },

        new User
        {
            FullName = "Engineer Three",
            Email = "engineer3@sitetrack.demo",
            PhoneNumber = "0790000006",
            JobTitle = "Site Engineer",
            RoleId = roles["Site Engineer"].Id,

        },

        new User
        {
            FullName = "Engineer Four",
            Email = "engineer4@sitetrack.demo",
            PhoneNumber = "0790000007",
            JobTitle = "Site Engineer",
            RoleId = roles["Site Engineer"].Id,

        }
    };

            var existingEmails = await context.Users
     .Select(u => u.Email)
     .ToHashSetAsync();

            foreach (var user in users)
            {
                if (!existingEmails.Contains(user.Email))
                {
                    user.PasswordHash =
                        BCrypt.Net.BCrypt.HashPassword(password);

                    context.Users.Add(user);
                }
            }

            await context.SaveChangesAsync();


        }
    }
}
