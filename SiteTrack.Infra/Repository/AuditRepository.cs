
using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Exceptions;
using SiteTrack.Core.Repository;
using SiteTrack.Infra.Data;

namespace SiteTrack.Infra.Repository
{
    public class AuditRepository(AppDbContext context) : IAuditRepository
    {
        // Creates and persists an audit log entry.
        public async Task AddAsync(AuditLog auditLog)
        {
            context.AuditLogs.Add(auditLog);
            await context.SaveChangesAsync();
        }

        // Gets audit logs with optional search, filters, and pagination.
        public async Task<PageResult<AuditLog>> GetAuditLogsAsync(
            AuditLogQueryParameters parameters)
        {
            DateTime? fromUtc = parameters.FromDate.HasValue
                ? EnsureUtc(parameters.FromDate.Value)
                : null;

            DateTime? toUtc = parameters.ToDate.HasValue
                ? EnsureUtc(parameters.ToDate.Value)
                : null;

            if (fromUtc.HasValue &&
                toUtc.HasValue &&
                fromUtc.Value > toUtc.Value)
            {
                throw new BadRequestException(
                    "FromDate cannot be later than ToDate.");
            }

            var query = context.AuditLogs
                .AsNoTracking()
                .Include(a => a.User)
                .AsQueryable();

            // Filter by user.
            if (parameters.UserId.HasValue)
            {
                query = query.Where(a =>
                    a.UserId == parameters.UserId.Value);
            }

            // Filter by action.
            if (!string.IsNullOrWhiteSpace(parameters.Action))
            {
                query = query.Where(a =>
                    EF.Functions.ILike(
                        a.Action,
                        $"%{parameters.Action.Trim()}%"));
            }

            // Filter by entity name.
            if (!string.IsNullOrWhiteSpace(parameters.EntityName))
            {
                query = query.Where(a =>
                    EF.Functions.ILike(
                        a.EntityName,
                        $"%{parameters.EntityName.Trim()}%"));
            }

            // Filter by date range.
            if (fromUtc.HasValue)
            {
                query = query.Where(a =>
                    a.Timestamp >= fromUtc.Value);
            }

            if (toUtc.HasValue)
            {
                if (parameters.ToDate!.Value.TimeOfDay == TimeSpan.Zero)
                {
                    var nextDayUtc = toUtc.Value.Date.AddDays(1);

                    query = query.Where(a =>
                        a.Timestamp < nextDayUtc);
                }
                else
                {
                    query = query.Where(a =>
                        a.Timestamp <= toUtc.Value);
                }
            }

            // Search across user name and audit log details.
            if (!string.IsNullOrWhiteSpace(parameters.Search))
            {
                var search = $"%{parameters.Search.Trim()}%";

                query = query.Where(a =>
                    (a.User != null &&
                     EF.Functions.ILike(a.User.FullName, search)) ||
                    EF.Functions.ILike(a.Action, search) ||
                    EF.Functions.ILike(a.EntityName, search) ||
                    (a.Details != null &&
                     EF.Functions.ILike(a.Details, search)));
            }

            // Calculate total count before pagination.
            var totalCount = await query.CountAsync();

            // Normalize pagination values.
            var page = parameters.Page < 1 ? 1 : parameters.Page;
            var pageSize = parameters.PageSize < 1
                ? 10
                : Math.Min(parameters.PageSize, 100);

            var items = await query
                .OrderByDescending(a => a.Timestamp)
                .ThenByDescending(a => a.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PageResult<AuditLog>(
                items,
                page,
                pageSize,
                totalCount);
        }

        // Converts DateTime to UTC for PostgreSQL compatibility.
        private static DateTime EnsureUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
        }
    }
}
