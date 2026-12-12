
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SiteTrack.Core.Entities;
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
