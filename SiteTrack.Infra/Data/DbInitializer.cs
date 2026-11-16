
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;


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

        public static async Task SeedProjectsAsync(AppDbContext context)
        {
            // Check if there is any projects in DB
            if (await context.Projects.AnyAsync()) return;

            var users = await context.Users.ToDictionaryAsync(u => u.Email);
            var manager1 = users["manager1@sitetrack.demo"];
            var manager2 = users["manager2@sitetrack.demo"];
            var eng1 = users["engineer1@sitetrack.demo"];
            var eng2 = users["engineer2@sitetrack.demo"];
            var eng3 = users["engineer3@sitetrack.demo"];
            var eng4 = users["engineer4@sitetrack.demo"];

            var now = DateTime.UtcNow;

            // Project 1
            var proj1 = new Project
            {
                Name = "Al-Noor Residential Complex",
                Code = "PRJ-2026-001",
                ClientName = "Al-Noor Real Estate Development",
                Location = "Irbid - Petra Street",
                StartDate = now.AddMonths(-3),
                PlannedEndDate = now.AddMonths(6),
                Budget = 800_000.00m,
                CoverPhotoUrl = "https://i0.wp.com/alamerah-sg.com/wp-content/uploads/2025/06/Asset-45.png",
                Status = ProjectStatus.Active,
                ManagerId = manager1.Id
            };

            // Project 2
            var proj2 = new Project
            {
                Name = "Amman Rotana Tower",
                Code = "PRJ-2026-002",
                ClientName = "Jordan Horizon Developments",
                Location = "Amman - 7th Circle",
                StartDate = now.AddMonths(-5),
                PlannedEndDate = now.AddMonths(9),
                Budget = 3_200_000.00m,
                CoverPhotoUrl = "https://www.hoteliermiddleeast.com/2021/05/djBhmRdN-Amman-Rotana_0.jpg",
                Status = ProjectStatus.Active,
                ManagerId = manager2.Id
            };

            var proj3 = new Project
            {
                Name = "Petra Logistics Hub",
                Code = "PRJ-2026-003",
                ClientName = "Red Sea Freight & Logistics",
                Location = "Aqaba - Port Area",
                StartDate = now.AddMonths(1),
                PlannedEndDate = now.AddMonths(14),
                Budget = 850_000.00m,
                CoverPhotoUrl = "https://images.unsplash.com/photo-1586528116311-ad8dd3c8310d?q=80&w=1200",
                Status = ProjectStatus.Planning,
                ManagerId = manager1.Id
            };

            // Add the three projects int Projects table
            context.Projects.AddRange(proj1, proj2, proj3);
            await context.SaveChangesAsync();

            // Project Members
            var members = new List<ProjectMember>
            {
                // Project 1 Members
                new() {
                    ProjectId = proj1.Id,
                    UserId = manager1.Id,
                    ProjectRole = "Project Manager",
                    JoinedAt= now.AddMonths(-3)
                },
                new()
                {
                    ProjectId= proj1.Id,
                    UserId= eng1.Id,
                    ProjectRole= "Site Enginner",
                    JoinedAt = now.AddMonths(-3)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    UserId = eng2.Id,
                    ProjectRole = "Site Engineer",
                    JoinedAt = now.AddMonths(-3)
                },

                // Project 2 Members
                new() 
                { 
                    ProjectId = proj2.Id,
                    UserId = manager2.Id,
                    ProjectRole = "Project Manager",
                    JoinedAt = now.AddMonths(-5) 
                },
                new() 
                { 
                    ProjectId = proj2.Id,
                    UserId = eng2.Id,
                    ProjectRole = "Site Engineer",
                    JoinedAt = now.AddMonths(-5) 
                },
                new() 
                { 
                    ProjectId = proj2.Id,
                    UserId = eng3.Id,
                    ProjectRole = "Site Engineer",
                    JoinedAt = now.AddMonths(-5) 
                },

                // Project 3 Members
                new() 
                { 
                    ProjectId = proj3.Id,
                    UserId = manager1.Id,
                    ProjectRole = "Project Manager",
                    JoinedAt = now.AddMonths(-1) 
                },
                new() 
                { 
                    ProjectId = proj3.Id,
                    UserId = eng3.Id,
                    ProjectRole = "Site Engineer",
                    JoinedAt = now.AddMonths(-1) 
                },
                new() 
                { 
                    ProjectId = proj3.Id,
                    UserId = eng4.Id,
                    ProjectRole = "Site Engineer",
                    JoinedAt = now.AddMonths(-1) 
                }
            };

            // Seed members into ProjectMembers table
            context.ProjectMembers.AddRange(members);
            await context.SaveChangesAsync();
        }

        
    }
}
