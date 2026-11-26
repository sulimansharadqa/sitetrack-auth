using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using System;

namespace SiteTrack.Core.Mappings
{
    public static class SnagMapping
    {
        // Maps CreateSnagDto -> Snag entity (Initial status is always Open)
        public static Snag ToEntity(
            this CreateSnagDto dto,
            int projectId,
            int reportedById,
            string photoUrl)
        {
            return new Snag
            {
                ProjectId = projectId,
                Title = dto.Title.Trim(),
                Location = dto.Location.Trim(),
                Severity = dto.Severity,
                Status = SnagStatus.Open,
                ReportedById = reportedById,
                PhotoUrl = photoUrl,
                AssignedToId = null,
                DueDate = null,
                AfterPhotoUrl = null,
                ReopenReason = null,
                CreatedAt = DateTime.UtcNow,
                ClosedAt = null
            };
        }

        // Maps Snag entity -> SnagResponseDto
        public static SnagResponseDto ToResponseDto(this Snag snag)
        {
            return new SnagResponseDto(
                Id: snag.Id,
                ProjectId: snag.ProjectId,
                ProjectName: snag.Project?.Name ?? string.Empty,
                Title: snag.Title,
                Location: snag.Location,
                Severity: snag.Severity,
                Status: snag.Status,
                PhotoUrl: snag.PhotoUrl,
                AfterPhotoUrl: snag.AfterPhotoUrl,
                ReopenReason: snag.ReopenReason,
                DueDate: snag.DueDate,
                ClosedAt: snag.ClosedAt,
                CreatedAt: snag.CreatedAt,
                ReportedById: snag.ReportedById,
                ReportedByName: snag.ReportedBy?.FullName ?? string.Empty,
                AssignedToId: snag.AssignedToId,
                AssignedToName: snag.AssignedTo?.FullName
            );
        }

        // Helper to ensure all stored dates are explicitly Utc for PostgreSQL / Npgsql
        public static DateTime EnsureUtc(DateTime dt)
        {
            return dt.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
                : dt.ToUniversalTime();
        }
    }
}
