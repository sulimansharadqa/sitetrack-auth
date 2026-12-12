
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteTrack.Core.Entities;
using System.Text.Json;

namespace SiteTrack.Infra.Data.Configurations
{
    public class DailyReportConfiguration : IEntityTypeConfiguration<DailyReport>
    {
        public void Configure(EntityTypeBuilder<DailyReport> builder)
        {
            // Table and Primary Key
            builder.ToTable("DailyReports");
            builder.HasKey(r => r.Id);

            // Required Properties
            builder.Property(r => r.ReportDate)
                .IsRequired();

            builder.Property(r => r.Weather)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(r => r.WorkersCount)
                .IsRequired();

            builder.Property(r => r.WorkDone)
                .IsRequired()
                .HasMaxLength(4000);

            builder.Property(r => r.Problems)
                .HasMaxLength(2000);

            builder.Property(r => r.CreatedAt)
                .IsRequired();

            // Store PhotoUrls as JSONB
            var photoUrlsConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<List<string>, string>(
                urls => JsonSerializer.Serialize(urls, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>()
            );

            var photoUrlsComparer = new ValueComparer<List<string>>(
                (a, b) => a!.SequenceEqual(b!),
                urls => urls.Aggregate(0, (hash, url) => HashCode.Combine(hash, url.GetHashCode())),
                urls => urls.ToList()
            );

            builder.Property(r => r.PhotoUrls)
                .HasConversion(photoUrlsConverter)
                .HasColumnType("jsonb")
                .Metadata.SetValueComparer(photoUrlsComparer);

            // Project Relationship
            builder.HasOne(r => r.Project)
                .WithMany(p => p.DailyReports)
                .HasForeignKey(r => r.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // Author Relationship
            builder.HasOne(r => r.Author)
                .WithMany()
                .HasForeignKey(r => r.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique Index
            builder.HasIndex(r => new
            {
                r.ProjectId,
                r.AuthorId,
                r.ReportDate
            })
                .IsUnique();
        }
    }
}
