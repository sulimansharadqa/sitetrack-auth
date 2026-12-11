using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SiteTrack.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Infra.Data
{
    public class AppDbContext(
        DbContextOptions<AppDbContext> options,
        IConfiguration configuration)
        : DbContext(options)
    {
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
        public DbSet<ProjectDocument> Documents => Set<ProjectDocument>();

        public DbSet<TaskComment> TaskComments => Set<TaskComment>();
        public DbSet<DailyReport> DailyReports => Set<DailyReport>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

        public DbSet<Snag> Snags => Set<Snag>();
        public DbSet<Notification> Notifications => Set<Notification>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Automatically discovers and applies all IEntityTypeConfiguration classes in this assembly
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder
                .UseAsyncSeeding(async (context, _, cancellationToken) =>
                {
                    var db = (AppDbContext)context;
                    await DbInitializer.SeedRolesAsync(db);
                    await DbInitializer.SeedUsersAsync(db, configuration);
                    await DbInitializer.SeedProjectsAsync(db);
                    await DbInitializer.SeedTasksAsync(db);
                    await DbInitializer.SeedDocumentsAsync(db);
                    await DbInitializer.SeedDailyReportsAsync(db);
                    await DbInitializer.SeedSnagsAsync(db);
                    await DbInitializer.SeedNotificationsAsync(db);
                })
                .UseSeeding((context, _) =>
                {
                    var db = (AppDbContext)context;
                    DbInitializer.SeedRolesAsync(db).GetAwaiter().GetResult();
                    DbInitializer.SeedUsersAsync(db, configuration).GetAwaiter().GetResult();
                    DbInitializer.SeedProjectsAsync(db).GetAwaiter().GetResult();
                    DbInitializer.SeedTasksAsync(db).GetAwaiter().GetResult();
                    DbInitializer.SeedDocumentsAsync(db).GetAwaiter().GetResult();
                    DbInitializer.SeedDailyReportsAsync(db).GetAwaiter().GetResult();
                    DbInitializer.SeedSnagsAsync(db).GetAwaiter().GetResult();
                    DbInitializer.SeedNotificationsAsync(db).GetAwaiter().GetResult();
                });
        }
    }
}
