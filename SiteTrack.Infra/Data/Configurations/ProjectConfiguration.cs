using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteTrack.Core.Entities;

namespace SiteTrack.Infra.Data.Configurations
{
    public class ProjectConfiguration : IEntityTypeConfiguration<Project>
    {
        public void Configure(EntityTypeBuilder<Project> builder)
        {
            builder.ToTable("Projects");
            builder.HasKey(p => p.Id);
            builder.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(200);

            //Unique Code
            builder.Property(p => p.Code)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(p => p.Code)
                .IsUnique();

            builder.Property(p => p.ClientName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(p => p.Location)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(p => p.Budget).HasPrecision(18, 2);

            builder.Property(p => p.CoverPhotoUrl).HasMaxLength(500);

            
            builder.Property(p => p.Status)
                .HasConversion<string>() // Store enum as readable string in PostgreSQL
                .HasMaxLength(50);

            // Relationship: Manager -> Project (Restrict delete)
            builder.HasOne(p => p.Manager)
                .WithMany()
                .HasForeignKey(p => p.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: Project -> Tasks (Cascade delete)
            builder.HasMany(p=> p.Tasks)
                .WithOne(t=> t.Project)
                .HasForeignKey(t=> t.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            //Relationship: Project -> Documents (Cascade delete)
            builder.HasMany(p => p.Documents)
                .WithOne(d => d.Project)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
                
        }
    }
}
