using System;
using System.Collections.Generic;
using System.Text;


    namespace SiteTrack.Core.Entities
    {
        public class User
        {
            public int Id { get; set; }

            public int RoleId { get; set; }

            public string FullName { get; set; } = string.Empty;

            public string Email { get; set; } = string.Empty;

            public string PhoneNumber { get; set; } = string.Empty;

            public string JobTitle { get; set; } = string.Empty;

            public string? PhotoUrl { get; set; }

            public string PasswordHash { get; set; } = string.Empty;

            public bool IsActive { get; set; } = true;

            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

            // Navigation Property
            public Role Role { get; set; } = null!;

            public ICollection<ProjectMember> ProjectMembers { get; set; }
                = new List<ProjectMember>();
        }
    }

