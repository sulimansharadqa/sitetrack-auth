using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteTrack.Core.Entities;

namespace SiteTrack.Infra.Data.Configurations
{
    public class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
    {
        public void Configure(EntityTypeBuilder<ProjectTask> builder)
        {
            builder.ToTable("ProjectTasks");

            builder.HasKey(t => t.Id);

            builder.Property(t => t.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(t => t.Description).HasMaxLength(2000);

            builder.Property(t => t.Phase)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(t => t.Priority)
                .HasConversion<string>() // Store enum as readable string in PostgreSQL
                .HasMaxLength(20);

            builder.Property(t => t.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(t => t.ReturnReason)
            .HasMaxLength(1000);

            // Relationship: Project -> Tasks
            builder.HasOne(t => t.Project)
                .WithMany(p => p.Tasks)
                .HasForeignKey(t => t.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship: Assignee -> Task (Restrict delete)
            builder.HasOne(t => t.Assignee)
                .WithMany()
                .HasForeignKey(t => t.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: Task -> Comments
            builder.HasMany(t => t.Comments)
                .WithOne(c => c.Task)
                .HasForeignKey(c => c.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            // Performance index for task filtering & Hangfire overdue jobs
            builder.HasIndex(t => new { t.ProjectId, t.Status, t.DueDate });
        }
    }
}
