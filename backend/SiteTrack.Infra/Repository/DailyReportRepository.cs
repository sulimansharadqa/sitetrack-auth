
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;

namespace SiteTrack.Infra.Repository
{
    public class DailyReportRepository(AppDbContext db)
        : IDailyReportRepository
    {
        private const string UniqueReportIndex =
            "IX_DailyReports_ProjectId_AuthorId_ReportDate";

        public async Task<bool> ExistsAsync(
            int projectId,
            int authorId,
            DateOnly reportDate)
        {
            return await db.DailyReports.AnyAsync(r =>
                r.ProjectId == projectId &&
                r.AuthorId == authorId &&
                r.ReportDate == reportDate);
        }

        public async Task<List<Project>> GetReportingProjectsAsync(
    int userId,
    bool isManager)
        {
            var query = db.Projects
                .AsNoTracking()
                .Where(p => p.Status == ProjectStatus.Active);

            query = isManager
                ? query.Where(p => p.ManagerId == userId)
                : query.Where(p => p.Members.Any(m => m.UserId == userId));

            return await query
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<Dictionary<int, int>> GetReportIdsByProjectAsync(
            int authorId,
            DateOnly reportDate)
        {
            // The unique index allows one report per project, author and date.
            return await db.DailyReports
                .AsNoTracking()
                .Where(r =>
                    r.AuthorId == authorId &&
                    r.ReportDate == reportDate)
                .ToDictionaryAsync(r => r.ProjectId, r => r.Id);
        }

        public async Task<List<DailyReport>> GetProjectTimelineAsync(
            int projectId)
        {
            return await db.DailyReports
                .AsNoTracking()
                .Include(r => r.Project)
                .Include(r => r.Author)
                .Where(r => r.ProjectId == projectId)
                .OrderByDescending(r => r.ReportDate)
                .ThenByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .ToListAsync();
        }

        public async Task<DailyReport?> GetByIdAsync(
            int projectId,
            int reportId)
        {
            return await db.DailyReports
                .AsNoTracking()
                .Include(r => r.Project)
                .Include(r => r.Author)
                .FirstOrDefaultAsync(r =>
                    r.ProjectId == projectId &&
                    r.Id == reportId);
        }

        public async Task<DailyReport> CreateAsync(
            DailyReport dailyReport)
        {
            db.DailyReports.Add(dailyReport);

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException postgresException &&
                      postgresException.SqlState ==
                          PostgresErrorCodes.UniqueViolation &&
                      postgresException.ConstraintName ==
                          UniqueReportIndex)
            {
                throw new ConflictException(
                    "You have already submitted a report for this date.");
            }

            // Load navigation properties for the response mapping.
            await db.Entry(dailyReport)
                .Reference(r => r.Project)
                .LoadAsync();

            await db.Entry(dailyReport)
                .Reference(r => r.Author)
                .LoadAsync();

            return dailyReport;
        }
    }
}
