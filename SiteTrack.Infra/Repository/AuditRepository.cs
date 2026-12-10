using Microsoft.EntityFrameworkCore;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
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
            if (parameters.FromDate.HasValue)
            {
                query = query.Where(a =>
                    a.Timestamp >= parameters.FromDate.Value);
            }

            if (parameters.ToDate.HasValue)
            {
                query = query.Where(a =>
                    a.Timestamp <= parameters.ToDate.Value);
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
                : Math.Min(parameters.PageSize, 50);

            var logs = await query
                .OrderByDescending(a => a.Timestamp)
                .ThenByDescending(a => a.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PageResult<AuditLog>(
                logs,
                page,
                pageSize,
                totalCount);
        }
    }
}