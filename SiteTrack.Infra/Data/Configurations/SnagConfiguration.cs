using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteTrack.Core.Entities;

namespace SiteTrack.Infra.Data.Configurations
{
    public class SnagConfiguration : IEntityTypeConfiguration<Snag>
    {
        public void Configure(EntityTypeBuilder<Snag> builder)
        {
            builder.ToTable("Snags");
            builder.HasKey(s => s.Id);

            builder.Property(s => s.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(s => s.Location)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(s => s.Severity)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(s => s.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(s => s.PhotoUrl)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(s => s.AfterPhotoUrl)
                .HasMaxLength(500);

            builder.Property(s => s.ReopenReason)
                .HasMaxLength(1000);

            builder.Property(s => s.CreatedAt)
                .IsRequired();

            // Relationship: Project -> Snags (Cascade delete)
            builder.HasOne(s => s.Project)
                .WithMany(p => p.Snags)
                .HasForeignKey(s => s.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship: ReportedBy -> User (Restrict delete)
            builder.HasOne(s => s.ReportedBy)
                .WithMany()
                .HasForeignKey(s => s.ReportedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: AssignedTo -> User (Restrict delete)
            builder.HasOne(s => s.AssignedTo)
                .WithMany()
                .HasForeignKey(s => s.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes for filtering & dashboard charts
            builder.HasIndex(s => new { s.ProjectId, s.Status });
            builder.HasIndex(s => s.AssignedToId);
        }

    }
}
