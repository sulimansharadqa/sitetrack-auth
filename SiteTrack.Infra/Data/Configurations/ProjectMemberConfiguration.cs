
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteTrack.Core.Entities;

namespace SiteTrack.Infra.Data.Configurations
{
    public class ProjectMemberConfiguration
        : IEntityTypeConfiguration<ProjectMember>
    {
        public void Configure(EntityTypeBuilder<ProjectMember> builder)
        {
            // Table Name
            builder.ToTable("ProjectMembers");

            // Composite Primary Key
            builder.HasKey(pm => new
            {
                pm.ProjectId,
                pm.UserId
            });

            // Properties
            builder.Property(pm => pm.ProjectRole)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(pm => pm.JoinedAt)
                .IsRequired();

            // Relationship: Project - ProjectMembers
            builder.HasOne(pm => pm.Project)
                .WithMany(p => p.Members)
                .HasForeignKey(pm => pm.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship: User - ProjectMembers
            builder.HasOne(pm => pm.User)
                .WithMany(u => u.ProjectMembers)
                .HasForeignKey(pm => pm.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
