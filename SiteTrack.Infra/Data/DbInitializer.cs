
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

        public static async Task SeedTasksAsync(AppDbContext context)
        {
            // Check if there is any Tasks in DB
            if (await context.Tasks.AnyAsync()) return;

            // Search for projects by Code and users by Email to get IDs
            var projects = await context.Projects.ToDictionaryAsync(p => p.Code);
            var users = await context.Users.ToDictionaryAsync(u => u.Email);

            var proj1 = projects["PRJ-2026-001"];
            var proj2 = projects["PRJ-2026-002"];
            var proj3 = projects["PRJ-2026-003"];

            var eng1 = users["engineer1@sitetrack.demo"];
            var eng2 = users["engineer2@sitetrack.demo"];
            var eng3 = users["engineer3@sitetrack.demo"];
            var eng4 = users["engineer4@sitetrack.demo"];

            var now = DateTime.UtcNow;

            var tasks = new List<ProjectTask>
            {
                /*
                 * ===============================================
                 *              Project 1: 22 Tasks
                 * ===============================================             
                 */

                // Done Tasks
                new()
                {
                    ProjectId=proj1.Id,
                    AssigneeId= eng1.Id,
                    Title = "Site clearing and boundary fence setup",
                    Description = "Clear site debris, level northern sector and install perimeter fencing.",
                    Phase = "Foundations",
                    Priority= TaskPriority.High,
                    Status= TaskStatus.Done,
                    StartDate= now.AddDays(-60),
                    DueDate = now.AddDays(-55),
                    CompletedAt = now.AddDays(-54) // Before 8 weeks
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Bulk excavation for basement level 1",
                    Description = "Excavate 4,500 m³ of soil and rock up to benchmark -3.50m.",
                    Phase = "Foundations",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-53),
                    DueDate = now.AddDays(-48),
                    CompletedAt = now.AddDays(-47) // Before 7 weeks
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Blinding concrete pouring under isolated footings",
                    Description = "Pour 10cm class B15 blinding concrete for isolated footings F1-F8.",
                    Phase = "Foundations",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-46),
                    DueDate = now.AddDays(-42),
                    CompletedAt = now.AddDays(-41) // Before 6 weeks
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Steel reinforcement installation for main raft",
                    Description = "Tie high-tensile steel rebars Ø16mm and Ø20mm as per structural sheet S-04.",
                    Phase = "Foundations",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-40),
                    DueDate = now.AddDays(-35),
                    CompletedAt = now.AddDays(-34) // Before 5 weeks
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Raft foundation concrete casting (600 m³)",
                    Description = "Continuous pour of C35 ready-mix concrete with dual concrete pumps.",
                    Phase = "Foundations",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-33),
                    DueDate = now.AddDays(-30),
                    CompletedAt = now.AddDays(-28) // Before 4 weeks
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Basement retaining wall waterproofing",
                    Description = "Apply two coats of SBS bituminous membrane and protective boards.",
                    Phase = "Structure",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-27),
                    DueDate = now.AddDays(-22),
                    CompletedAt = now.AddDays(-21) // Before 3 weeks
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Formwork for ground floor columns (Grid A1-D4)",
                    Description = "Erect metallic column formwork and ensure plumb line accuracy.",
                    Phase = "Structure",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-20),
                    DueDate = now.AddDays(-15),
                    CompletedAt = now.AddDays(-14) // Before 2 weeks
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Casting ground floor columns",
                    Description = "Cast 16 rectangular columns with C35 concrete and cube test samples.",
                    Phase = "Structure",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-13),
                    DueDate = now.AddDays(-8),
                    CompletedAt = now.AddDays(-7) // Before 1 week
                },

                // OVERDUE Tasks (DueDate < now && Status != Done)
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Ground floor slab scaffolding and shuttering",
                    Description = "Erect cup-lock scaffolding system for 450 m² solid slab.",
                    Phase = "Structure",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.InProgress,
                    StartDate = now.AddDays(-12),
                    DueDate = now.AddDays(-3) // Overdue by 3 days
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Plumbing rough-in sleeves for ground floor slab",
                    Description = "Fix UPVC drainage sleeves through slab according to MEP plan P-02.",
                    Phase = "MEP",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(-8),
                    DueDate = now.AddDays(-2) // Overdue by 2 days
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Basement drainage sumppump delivery inspection",
                    Description = "Verify pump specs against approved submittal before mechanical sign-off.",
                    Phase = "MEP",
                    Priority = TaskPriority.Low,
                    Status = TaskStatus.Blocked,
                    StartDate = now.AddDays(-14),
                    DueDate = now.AddDays(-5), // Overdue & Blocked
                    ReturnReason = "Supplier sent incorrect horsepower rating (2HP instead of 3HP)."
                },

                // IN PROGRESS Tasks
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Electrical conduit laying in ground floor ceiling",
                    Description = "Install heavy-duty PVC conduits and ceiling junction boxes.",
                    Phase = "MEP",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.InProgress,
                    StartDate = now.AddDays(-4)
                    , DueDate = now.AddDays(4)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "External boundary retaining wall backfilling",
                    Description = "Backfill in 30cm compacted layers with density test verification.",
                    Phase = "Structure",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.InProgress,
                    StartDate = now.AddDays(-2),
                    DueDate = now.AddDays(6)
                },

                // IN REVIEW Tasks (Submitted for Poject Manager Review)
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Ground floor slab reinforcement inspection",
                    Description = "Rebar layout completed; awaiting PM formal sign-off before casting.",
                    Phase = "Structure",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.InReview,
                    StartDate = now.AddDays(-5),
                    DueDate = now.AddDays(1)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Concrete compressive test results (28 days)",
                    Description = "Test reports compiled from accredited lab for raft foundation core samples.",
                    Phase = "Foundations",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.InReview,
                    StartDate = now.AddDays(-6),
                    DueDate = now.AddDays(2)
                },

                // BLOCKED Tasks
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "First floor post-tension cable threading",
                    Description = "Thread unbonded PT strands inside plastic flat ducts.",
                    Phase = "Structure",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.Blocked,
                    StartDate = now.AddDays(-2),
                    DueDate = now.AddDays(8),
                    ReturnReason = "Post-tension specialist subcontractor missing safety permit on site."
                },

                // To Do Tasks
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Pouring first floor solid slab",
                    Description = "Schedule concrete batching plant and order 320 m³ C35 concrete.",
                    Phase = "Structure",
                    Priority = TaskPriority.Critical
                    , Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(3),
                    DueDate = now.AddDays(10)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Hollow block masonry for basement partition walls",
                    Description = "Construct 15cm concrete masonry unit walls in service rooms.",
                    Phase = "Finishing",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(7),
                    DueDate = now.AddDays(18)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Internal wall cement plastering base coat",
                    Description = "Apply spatter dash slurry coat (rush) on basement concrete walls.",
                    Phase = "Finishing",
                    Priority = TaskPriority.Low,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(12),
                    DueDate = now.AddDays(22)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Procurement of passenger elevator equipment",
                    Description = "Finalize purchase order with Schindler Jordan for 2 traction lifts.",
                    Phase = "MEP",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(14),
                    DueDate = now.AddDays(30)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng1.Id,
                    Title = "Aluminum window frames submittal review",
                    Description = "Submit thermal break aluminum profile shop drawings to consultant.",
                    Phase = "Finishing",
                    Priority = TaskPriority.Low,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(18),
                    DueDate = now.AddDays(32)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    AssigneeId = eng2.Id,
                    Title = "Rooftop thermal and moisture insulation prep",
                    Description = "Clean roof surface and lay screed with 1.5% rainwater slope.",
                    Phase = "Finishing",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(25),
                    DueDate = now.AddDays(40)
                },

                /*
                 * ===============================================
                 *              Project 2: 16 Tasks
                 * ===============================================             
                 */

                //Done Tasks
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng3.Id,
                    Title = "Deep secant pile wall drilling and casting",
                    Description = "Drill and cast 120 secant piles Ø800mm along adjacent road side.",
                    Phase = "Foundations",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-75),
                    DueDate = now.AddDays(-60),
                    CompletedAt = now.AddDays(-58) // Done before 8 Weeks
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng2.Id,
                    Title = "Ground anchor prestressing and tension tests",
                    Description = "Tension 60 ground tieback anchors to 450 kN proof load.",
                    Phase = "Foundations",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-55),
                    DueDate = now.AddDays(-44),
                    CompletedAt = now.AddDays(-43) // Done before 6 Weeks
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng3.Id,
                    Title = "Core wall slipform assembly and test lift",
                    Description = "Assemble hydraulic climbing formwork for central elevator elevator core.",
                    Phase = "Structure",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-38),
                    DueDate = now.AddDays(-28),
                    CompletedAt = now.AddDays(-27) // Done before 4 Weeks
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng2.Id,
                    Title = "Floor 1 & 2 steel column fireproofing spray",
                    Description = "Apply vermiculite fire spray to achieve 120-minute fire rating.",
                    Phase = "Structure",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-24),
                    DueDate = now.AddDays(-15),
                    CompletedAt = now.AddDays(-13) // Done before 2 Weeks
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng3.Id,
                    Title = "HVAC main chilled water risers installation",
                    Description = "Weld 8-inch seamless carbon steel chilled water supply pipes.",
                    Phase = "MEP",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.Done,
                    StartDate = now.AddDays(-18),
                    DueDate = now.AddDays(-9),
                    CompletedAt = now.AddDays(-8) // Done before 1 Weeks
                },

                // OVERDUE Tasks
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng2.Id,
                    Title = "Level 3 composite steel deck slab casting",
                    Description = "Install corrugated galvanized deck and cast 12cm lightweight concrete.",
                    Phase = "Structure",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.InProgress,
                    StartDate = now.AddDays(-10),
                    DueDate = now.AddDays(-4) // Overdue by 4 days
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng3.Id,
                    Title = "Substation transformer delivery & positioning",
                    Description = "Position 1500 kVA dry-type transformer inside electrical vault.",
                    Phase = "MEP",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(-12),
                    DueDate = now.AddDays(-1) // Overdue by 1 day
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng2.Id,
                    Title = "Curtain wall glass bracket laser alignment",
                    Description = "Survey and align exterior aluminum brackets for unitized facade.",
                    Phase = "Finishing",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.Blocked,
                    StartDate = now.AddDays(-15),
                    DueDate = now.AddDays(-6), // Overdue & Blocked
                    ReturnReason = "Extreme gusty winds halted tower crane operations on south face."
                },

                // IN PROGRESS Tasks
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng3.Id,
                    Title = "Level 4 core wall hydraulic climbing and casting",
                    Description = "Raise core formwork by one level and pour 65 m³ high-strength C50 concrete.",
                    Phase = "Structure",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.InProgress,
                    StartDate = now.AddDays(-3),
                    DueDate = now.AddDays(5)
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng2.Id,
                    Title = "Fire sprinkler main distribution line piping",
                    Description = "Install 4-inch black steel grooved piping across parking B2 ceiling.",
                    Phase = "MEP",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.InProgress,
                    StartDate = now.AddDays(-2),
                    DueDate = now.AddDays(7)
                },

                // IN REVIEW Tasks
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng3.Id,
                    Title = "Structural weld non-destructive testing (NDT)",
                    Description = "Ultrasonic testing of critical moment connection welds on level 3.",
                    Phase = "Structure",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.InReview,
                    StartDate = now.AddDays(-6),
                    DueDate = now.AddDays(1)
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng2.Id,
                    Title = "Earthing and lightning protection grid test",
                    Description = "Megger resistance test of earth pit electrodes (< 2 Ohms verified).",
                    Phase = "MEP",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.InReview,
                    StartDate = now.AddDays(-4),
                    DueDate = now.AddDays(2)
                },

                // BLOCKED Tasks
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng3.Id,
                    Title = "Smoke extraction ductwork hanging in corridor B1",
                    Description = "Hang fire-rated heavy gauge galvanised ductwork.",
                    Phase = "MEP",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.Blocked,
                    StartDate = now.AddDays(-1),
                    DueDate = now.AddDays(8),
                    ReturnReason = "Clashes detected between fire duct and drainage pipes at Grid C2."
                },

                // TO DO Tasks
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng2.Id,
                    Title = "Double-glazed unitized facade panels installation",
                    Description = "Install Low-E double glazing units on Levels 1 to 3.",
                    Phase = "Finishing",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(5),
                    DueDate = now.AddDays(20)
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng3.Id,
                    Title = "Building Management System (BMS) cabling",
                    Description = "Pull DDC controller cabling and sensor loops to central control room.",
                    Phase = "MEP",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(10),
                    DueDate = now.AddDays(25)
                },
                new()
                {
                    ProjectId = proj2.Id,
                    AssigneeId = eng2.Id,
                    Title = "Basement epoxy flooring preparation",
                    Description = "Shot-blast concrete floor slab and apply solvent-free epoxy primer.",
                    Phase = "Finishing",
                    Priority = TaskPriority.Low,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(20),
                    DueDate = now.AddDays(35)
                },

                /*
                 * ===============================================
                 *              Project 3: 16 Tasks 5 Tasks (Planning Stage
                 * ===============================================             
                 */

                new()
                {
                    ProjectId = proj3.Id,
                    AssigneeId = eng3.Id,
                    Title = "Topographical survey and boundary pegs benchmark",
                    Description = "Establish GPS coordinates and site benchmark pegs for Aqaba plot.",
                    Phase = "Foundations",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(10),
                    DueDate = now.AddDays(18)
                },
                new()
                {
                    ProjectId = proj3.Id,
                    AssigneeId = eng4.Id,
                    Title = "Soil investigation borings and geotechnical report",
                    Description = "Drill 6 boreholes to 15m depth and determine soil bearing capacity.",
                    Phase = "Foundations",
                    Priority = TaskPriority.Critical,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(12),
                    DueDate = now.AddDays(25)
                },
                new()
                {
                    ProjectId = proj3.Id,
                    AssigneeId = eng3.Id,
                    Title = "Temporary site power and water connection permits",
                    Description = "Liaise with EDCO and Aqaba Water Company for utility meter approvals.",
                    Phase = "Foundations",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(15),
                    DueDate = now.AddDays(28)
                },
                new()
                {
                    ProjectId = proj3.Id,
                    AssigneeId = eng4.Id,
                    Title = "Pre-engineered steel building (PEB) tender review",
                    Description = "Evaluate structural steel bids from Zamil Steel and Kirby.",
                    Phase = "Structure",
                    Priority = TaskPriority.High,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(20),
                    DueDate = now.AddDays(35)
                },
                new()
                {
                    ProjectId = proj3.Id,
                    AssigneeId = eng4.Id,
                    Title = "Heavy duty industrial slab design review",
                    Description = "Verify laser screed jointless fiber-reinforced floor specifications.",
                    Phase = "Structure",
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.ToDo,
                    StartDate = now.AddDays(25),
                    DueDate = now.AddDays(40)
                }
            };

            // Seed tasks into Tasks table
            context.Tasks.AddRange(tasks);
            await context.SaveChangesAsync();
        }

        public static async Task SeedDocumentsAsync(AppDbContext context)
        {
            // Check if there is any Documents in DB
            if (await context.Documents.AnyAsync()) return;
            var projects = await context.Projects.ToDictionaryAsync(p => p.Code);
            var users = await context.Users.ToDictionaryAsync(u => u.Email);

            var proj1 = projects["PRJ-2026-001"];
            var proj2 = projects["PRJ-2026-002"];
            var proj3 = projects["PRJ-2026-003"];

            var manager1 = users["manager1@sitetrack.demo"];
            var manager2 = users["manager2@sitetrack.demo"];
            var eng2 = users["engineer2@sitetrack.demo"];

            var now = DateTime.UtcNow;

            var documents = new List<ProjectDocument>
            {
                // Project 1 Documents (Shows Version 1 & Version 2 for the same file name)
                new()
                {
                    ProjectId = proj1.Id,
                    Name = "Architectural_Plans.pdf",
                    Category = "Drawings",
                    FileUrl = "/uploads/documents/proj1_arch_v1.pdf",
                    Version = 1,
                    UploadedById = manager1.Id,
                    UploadedAt = now.AddMonths(-3)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    Name = "Architectural_Plans.pdf",
                    Category = "Drawings",
                    FileUrl = "/uploads/documents/proj1_arch_v2.pdf",
                    Version = 2,
                    UploadedById = manager1.Id,
                    UploadedAt = now.AddDays(-15)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    Name = "Municipality_Building_Permit.pdf",
                    Category = "Permits",
                    FileUrl = "/uploads/documents/proj1_permit.pdf",
                    Version = 1,
                    UploadedById = manager1.Id,
                    UploadedAt = now.AddMonths(-3)
                },
                new()
                {
                    ProjectId = proj1.Id,
                    Name = "Main_Civil_Contract.pdf",
                    Category = "Contracts",
                    FileUrl = "/uploads/documents/proj1_contract.pdf",
                    Version = 1,
                    UploadedById = manager1.Id,
                    UploadedAt = now.AddMonths(-3)
                },

                // Project 2 Documents
                new()
                {
                    ProjectId = proj2.Id,
                    Name = "Structural_Calculation_Report.pdf",
                    Category = "Specifications",
                    FileUrl = "/uploads/documents/proj2_structural.pdf",
                    Version = 1,
                    UploadedById = manager2.Id,
                    UploadedAt = now.AddMonths(-5)
                },
                new()
                {
                    ProjectId = proj2.Id,
                    Name = "Fire_Safety_Approval.pdf",
                    Category = "Permits",
                    FileUrl = "/uploads/documents/proj2_fire_safety.pdf",
                    Version = 1,
                    UploadedById = eng2.Id,
                    UploadedAt = now.AddMonths(-4)
                },

                // Project 3 Documents
                new()
                {
                    ProjectId = proj3.Id,
                    Name = "Environmental_Impact_Study.pdf",
                    Category = "Specifications",
                    FileUrl = "/uploads/documents/proj3_env_study.pdf",
                    Version = 1,
                    UploadedById = manager1.Id,
                    UploadedAt = now.AddDays(-10)
                }
            };

            // Seed documents into Documents table
            context.Documents.AddRange(documents);
            await context.SaveChangesAsync();
        }

        public static async Task SeedSnagsAsync(AppDbContext context)
        {
            if (await context.Snags.AnyAsync())
                return;

            var projects = await context.Projects
                .Include(p => p.Members)
                .OrderBy(p => p.Id)
                .ToListAsync();

            var users = await context.Users
                .Include(u => u.Role)
                .ToListAsync();

            if (projects.Count == 0 || users.Count == 0)
                return;

            // Helper to pick a valid member from a project (falls back to ManagerId if needed)
            int GetReporterId(Project project, int index)
            {
                var memberIds = project.Members.Select(m => m.UserId).ToList();
                return memberIds.Count > 0 ? memberIds[index % memberIds.Count] : project.ManagerId;
            }

            int GetAssigneeId(Project project, int index)
            {
                var engineerIds = project.Members
                    .Where(m => m.UserId != project.ManagerId)
                    .Select(m => m.UserId)
                    .ToList();

                return engineerIds.Count > 0 ? engineerIds[index % engineerIds.Count] : project.ManagerId;
            }

            var now = DateTime.UtcNow;

            SnagSeed[] snagTemplates =
             [
                 // --- 4 OPEN SNAGS (Reported with PhotoUrl, not yet assigned) ---
                 new("Hairline crack in load-bearing column C4", "Basement 1, Grid B4", SnagSeverity.Critical, SnagStatus.Open, 3),
                new("Exposed electrical conduit near stairwell", "Floor 2, Stairwell A", SnagSeverity.Major, SnagStatus.Open, 5),
                new("Uneven plaster finish on corridor wall", "Floor 1, North Corridor", SnagSeverity.Minor, SnagStatus.Open, 7),
                new("Water seepage around roof drainage pipe", "Roof Level, Sector 2", SnagSeverity.Critical, SnagStatus.Open, 2),

                // --- 4 ASSIGNED SNAGS (Assigned to project member with DueDate; 1 reopened) ---
                new("Missing firestop sealant around HVAC duct", "Floor 3, Mechanical Room", SnagSeverity.Critical, SnagStatus.Assigned, 2),
                new("Misaligned window frame anchoring bolts", "Floor 2, Room 204", SnagSeverity.Major, SnagStatus.Assigned, -1),
                new("Damaged ceramic floor tiles near lobby entrance", "Ground Floor, Main Lobby", SnagSeverity.Minor, SnagStatus.Assigned, 1,
                    Reopen: "Grout color does not match adjacent tiles; redo section."),
                new("Incomplete waterproofing membrane on balcony", "Floor 4, Suite 401", SnagSeverity.Major, SnagStatus.Assigned, 4),

                // --- 4 FIXED SNAGS (Assignee uploaded AfterPhotoUrl, waiting for PM verify) ---
                new("Exposed rebar cover below specification", "Foundation Pier P7", SnagSeverity.Critical, SnagStatus.Fixed, -2),
                new("Leaking P-trap under utility sink", "Floor 1, Janitor Closet", SnagSeverity.Minor, SnagStatus.Fixed, -1),
                new("Improperly grounded distribution panel", "Basement 1, Electrical Room", SnagSeverity.Major, SnagStatus.Fixed, 1),
                new("Door frame out of plumb by 8mm", "Floor 3, Room 302", SnagSeverity.Minor, SnagStatus.Fixed, 2),

                // --- 3 CLOSED SNAGS (Verified by PM with ClosedAt recorded) ---
                new("Concrete honeycombing on retaining wall", "West Perimeter Wall", SnagSeverity.Major, SnagStatus.Closed, -5),
                new("Missing safety guardrail on scaffolding", "East Elevation, Level 3", SnagSeverity.Critical, SnagStatus.Closed, -7),
                new("Scratched aluminum handrail finish", "Main Staircase, Level 1-2", SnagSeverity.Minor, SnagStatus.Closed, -4)
             ];

            var beforePhotoUrls = new[]
            {
                "https://images.unsplash.com/photo-1504307651254-35680f356dfd?w=1200",
                "https://images.unsplash.com/photo-1541888946425-d81bb19240f5?w=1200",
                "https://images.unsplash.com/photo-1503387762-592deb58ef4e?w=1200"
            };

            var afterPhotoUrls = new[]
            {
                "https://images.unsplash.com/photo-1581094794329-c8112a89af12?w=1200",
                "https://images.unsplash.com/photo-1590496793929-36417d3117de?w=1200"
            };

            var snags = new List<Snag>();

            for (int i = 0; i < snagTemplates.Length; i++)
            {
                var item = snagTemplates[i];
                var project = projects[i % projects.Count]; // Spreads 5 snags across each of the 3 projects
                var createdAt = now.AddDays(-(14 - i));
                var isAssignedOrBeyond = item.Status != SnagStatus.Open;
                var isFixedOrClosed = item.Status is SnagStatus.Fixed or SnagStatus.Closed;

                snags.Add(new Snag
                {
                    ProjectId = project.Id,
                    Title = item.Title,
                    Location = item.Location,
                    Severity = item.Severity,
                    Status = item.Status,
                    ReportedById = GetReporterId(project, i),
                    AssignedToId = isAssignedOrBeyond ? GetAssigneeId(project, i) : null,
                    DueDate = isAssignedOrBeyond ? now.AddDays(item.DaysOffset) : null,
                    PhotoUrl = beforePhotoUrls[i % beforePhotoUrls.Length],
                    AfterPhotoUrl = isFixedOrClosed ? afterPhotoUrls[i % afterPhotoUrls.Length] : null,
                    ReopenReason = item.Reopen,
                    CreatedAt = createdAt,
                    ClosedAt = item.Status == SnagStatus.Closed ? now.AddDays(-1) : null
                });
            }

            await context.Snags.AddRangeAsync(snags);
            await context.SaveChangesAsync();
        }

        public static async Task SeedNotificationsAsync(AppDbContext context)
        {
            if (await context.Notifications.AnyAsync())
                return;

            var users = await context.Users
                .Include(u => u.Role)
                .ToListAsync();

            var snags = await context.Snags
                .OrderBy(s => s.Id)
                .ToListAsync();

            if (users.Count == 0)
                return;

            var engineers = users.Where(u => u.Role?.Name == "SiteEngineer" || u.Role?.Name == "Site Engineer").ToList();
            var managers = users.Where(u => u.Role?.Name == "ProjectManager" || u.Role?.Name == "Project Manager").ToList();

            var targetEngineer = engineers.FirstOrDefault() ?? users.First();
            var targetManager = managers.FirstOrDefault() ?? users.First();
            var sampleSnag = snags.FirstOrDefault(s => s.Status == SnagStatus.Assigned);

            var now = DateTime.UtcNow;

            var notifications = new List<Notification>
    {
        new()
        {
            UserId = targetEngineer.Id,
            Title = "New Task Assigned",
            Message = "You have been assigned to 'Pour Foundation Concrete - North Wing'.",
            Link = "/my-tasks",
            IsRead = false,
            CreatedAt = now.AddHours(-5)
        },
        new()
        {
            UserId = targetEngineer.Id,
            Title = "Snag Assigned to You",
            Message = $"You were assigned snag: '{sampleSnag?.Title ?? "Missing firestop sealant"}'.",
            Link = sampleSnag != null ? $"/projects/{sampleSnag.ProjectId}/snags/{sampleSnag.Id}" : "/projects",
            IsRead = false,
            CreatedAt = now.AddHours(-3)
        },
        new()
        {
            UserId = targetEngineer.Id,
            Title = "Snag Reopened",
            Message = "Manager reopened 'Damaged ceramic floor tiles near lobby entrance': Grout color does not match.",
            Link = "/projects",
            IsRead = false,
            CreatedAt = now.AddHours(-1)
        },
        new()
        {
            UserId = targetEngineer.Id,
            Title = "Task Returned for Revision",
            Message = "Manager returned 'Steel Rebar Inspection': Please attach updated test certificate.",
            Link = "/my-tasks",
            IsRead = true,
            CreatedAt = now.AddDays(-1)
        },
        new()
        {
            UserId = targetManager.Id,
            Title = "Task Sent for Review",
            Message = "Site Engineer submitted 'Excavation & Grading Phase 1' for your approval.",
            Link = "/projects",
            IsRead = false,
            CreatedAt = now.AddHours(-2)
        },
        new()
        {
            UserId = targetManager.Id,
            Title = "Snag Marked as Fixed",
            Message = "An after-photo was uploaded for 'Exposed rebar cover below specification'. Ready to verify.",
            Link = "/projects",
            IsRead = true,
            CreatedAt = now.AddDays(-1)
        }
    };

            await context.Notifications.AddRangeAsync(notifications);
            await context.SaveChangesAsync();
        }

        public static async Task SeedDailyReportsAsync(AppDbContext context)
        {
            // 1. Get the two active projects only
            var project1 = await context.Projects
                .FirstOrDefaultAsync(p => p.Code == "PRJ-2026-001");

            var project2 = await context.Projects
                .FirstOrDefaultAsync(p => p.Code == "PRJ-2026-002");

            if (project1 == null || project2 == null)
                throw new InvalidOperationException(
                    "Required active projects were not found.");

            // 2. Get engineers who are members of these projects
            var users = await context.Users
                .Where(u =>
                    u.Email == "engineer1@sitetrack.demo" ||
                    u.Email == "engineer2@sitetrack.demo" ||
                    u.Email == "engineer3@sitetrack.demo")
                .ToDictionaryAsync(u => u.Email);

            var engineer1 = users["engineer1@sitetrack.demo"];
            var engineer2 = users["engineer2@sitetrack.demo"];
            var engineer3 = users["engineer3@sitetrack.demo"];

            // 3. Demo photo URLs (external placeholder images)
            var photoUrls = new List<string>
            {
                "https://images.unsplash.com/photo-1504307651254-35680f356dfd?w=1200",
                "https://images.unsplash.com/photo-1541888946425-d81bb19240f5?w=1200"
            };

            var weatherOptions = new[]
            {
                "Sunny",
                "Cloudy",
                "Partly Cloudy",
                "Windy",
                "Clear"
            };

            var workDescriptions = new[]
            {
                "Concrete pouring and reinforcement work completed.",
                "Steel reinforcement installation completed on site.",
                "Masonry work progressed on the ground floor.",
                "Electrical and plumbing installation continued.",
                "Foundation inspection and preparation completed.",
                "Wall plastering and surface preparation completed.",
                "Formwork installation completed for the next phase.",
                "Site cleaning and material organization completed.",
                "Floor preparation and leveling work completed.",
                "Quality inspection and finishing activities completed."
            };

            var reports = new List<DailyReport>();

            // 4. Create 10 reports for each active project
            for (int day = 1; day <= 10; day++)
            {
                var reportDate = DateOnly.FromDateTime(
                    DateTime.UtcNow.AddDays(-day));

                // Alternate between the project's two engineers
                var project1Author = day % 2 == 0 ? engineer1 : engineer2;
                var project2Author = day % 2 == 0 ? engineer2 : engineer3;

                var createdAt = DateTime.SpecifyKind(
                    reportDate.ToDateTime(new TimeOnly(15, 0)),
                    DateTimeKind.Utc);

                // Project 1
                reports.Add(new DailyReport
                {
                    ProjectId = project1.Id,
                    AuthorId = project1Author.Id,
                    ReportDate = reportDate,
                    Weather = weatherOptions[(day - 1) % weatherOptions.Length],
                    WorkersCount = 12 + day,
                    WorkDone = workDescriptions[(day - 1) % workDescriptions.Length],
                    Problems = day % 3 == 0
                        ? "Minor material delivery delay."
                        : null,
                    PhotoUrls = new List<string>(photoUrls),
                    CreatedAt = createdAt
                });

                // Project 2
                reports.Add(new DailyReport
                {
                    ProjectId = project2.Id,
                    AuthorId = project2Author.Id,
                    ReportDate = reportDate,
                    Weather = weatherOptions[day % weatherOptions.Length],
                    WorkersCount = 15 + day,
                    WorkDone = workDescriptions[(day + 2) % workDescriptions.Length],
                    Problems = day % 4 == 0
                        ? "Minor equipment maintenance required."
                        : null,
                    PhotoUrls = new List<string>(photoUrls),
                    CreatedAt = createdAt
                });
            }

            // 5. Avoid duplicate reports if the seeder runs again
            var existingKeys = (await context.DailyReports
                .Select(r => new
                {
                    r.ProjectId,
                    r.AuthorId,
                    r.ReportDate
                })
                .ToListAsync())
                .Select(r => (r.ProjectId, r.AuthorId, r.ReportDate))
                .ToHashSet();

            var newReports = reports
                .Where(r => !existingKeys
                .Contains((r.ProjectId, r.AuthorId, r.ReportDate)))
                .ToList();

            if (newReports.Count > 0)
            {
                await context.DailyReports.AddRangeAsync(newReports);
                await context.SaveChangesAsync();
            }
        }
        private sealed record SnagSeed(
            string Title,
            string Location,
            SnagSeverity Severity,
            SnagStatus Status,
            int DaysOffset,
            string? Reopen = null);

    }
}
