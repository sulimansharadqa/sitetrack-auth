using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;
using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Mappings
{
    public static class ProjectMapping
    {
        // Map CreateProjectDto -> Project entity
        public static Project ToEntity(this CreateProjectDto dto, int managerId)
        {
            return new Project
            {
                Name = dto.Name.Trim(),
                Code = dto.Code.Trim(),
                ClientName = dto.ClientName.Trim(),
                Location = dto.Location.Trim(),
                StartDate = EnsureUtc(dto.StartDate),
                PlannedEndDate = EnsureUtc(dto.PlannedEndDate),
                Budget = dto.Budget,
                CoverPhotoUrl = dto.CoverPhotoUrl,
                Status = ProjectStatus.Planning,
                ManagerId = managerId
            };
        }

        // Apply UpdateProjectDto changes onto an existing Project entity
        public static void UpdateFromDto(this Project project, UpdateProjectDto dto)
        {
            project.Name = dto.Name.Trim();
            project.ClientName = dto.ClientName.Trim();
            project.Location = dto.Location.Trim();
            project.StartDate = EnsureUtc(dto.StartDate);
            project.PlannedEndDate = EnsureUtc(dto.PlannedEndDate);
            project.Budget = dto.Budget;
            project.CoverPhotoUrl = dto.CoverPhotoUrl;
            project.Status = dto.Status;
        }

        // Map Project -> ProjectListItemDto (for paginated list & cards)
        public static ProjectListItemDto ToListItemDto (this Project project)
        {
            var (totalTasks, doneTasks, progressPercent) = CalculateTaskProgress(project.Tasks);
            return new ProjectListItemDto(
                Id: project.Id,
                Name: project.Name,
                Code: project.Code,
                ClientName: project.ClientName,
                Location: project.Location,
                StartDate: project.StartDate,
                PlannedEndDate: project.PlannedEndDate,
                Budget: project.Budget,
                CoverPhotoUrl: project.CoverPhotoUrl,
                Status: project.Status,
                ManagerId: project.ManagerId,
                ManagerName: project.Manager?.FullName ?? string.Empty,
                TotalTasksCount: totalTasks,
                DoneTasksCount: doneTasks,
                ProgressPercent: progressPercent
                );
        }

        //Map Project -> ProjectDetailDto (Details + Members + Progress % + Latest 5 Reports + Open Snags)
        public static ProjectDetailDto ToDetailDto(this Project project)
        {
            var (totalTasks, doneTasks, progressPercent) = CalculateTaskProgress(project.Tasks);

            var members = (project.Members ?? [])
                .OrderBy(m => m.JoinedAt)
                .Select(m => m.ToMemberSummaryDto())
                .ToList();

            // Latest 5 daily reports ordered newest first
            var latestReports = (project.DailyReports ?? [])
                .OrderByDescending(r => r.ReportDate)
                .ThenByDescending(r => r.CreatedAt)
                .Take(5)
                .Select(r => r.ToDailyReportSummaryDto())
                .ToList();

            // Open snags are all snags where Status != Closed
            var openSnags = (project.Snags ?? [])
                .Where(s => s.Status != SnagStatus.Closed)
                .OrderByDescending(s => s.CreatedAt)
                .Select(s => s.ToOpenSnagSummaryDto())
                .ToList();

            return new ProjectDetailDto(
                Id: project.Id,
                Name: project.Name,
                Code: project.Code,
                ClientName: project.ClientName,
                Location: project.Location,
                StartDate: project.StartDate,
                PlannedEndDate: project.PlannedEndDate,
                Budget: project.Budget,
                CoverPhotoUrl: project.CoverPhotoUrl,
                Status: project.Status,
                ManagerId: project.ManagerId,
                ManagerName: project.Manager?.FullName ?? string.Empty,
                TotalTasksCount: totalTasks,
                DoneTasksCount: doneTasks,
                ProgressPercent: progressPercent,
                Members: members,
                LatestDailyReports: latestReports,
                OpenSnags: openSnags
            );
        }

        // Supporting item mappers for MemberSummary
        public static ProjectMemberSummaryDto ToMemberSummaryDto(this ProjectMember member)
        {
            return new ProjectMemberSummaryDto(
                UserId: member.UserId,
                FullName: member.User?.FullName ?? string.Empty,
                Email: member.User?.Email ?? string.Empty,
                JobTitle: member.User?.JobTitle ?? string.Empty,
                PhotoUrl: member.User?.PhotoUrl,
                ProjectRole: member.ProjectRole,
                JoinedAt: member.JoinedAt
            );
        }

        // Supporting item mappers for DailyReportSummary
        public static ProjectDailyReportSummaryDto ToDailyReportSummaryDto(this DailyReport report)
        {
            return new ProjectDailyReportSummaryDto(
                Id: report.Id,
                ReportDate: report.ReportDate,
                AuthorId: report.AuthorId,
                AuthorName: report.Author?.FullName ?? string.Empty,
                Weather: report.Weather,
                WorkersCount: report.WorkersCount,
                WorkDone: report.WorkDone,
                Problems: report.Problems,
                PhotoUrls: report.PhotoUrls ?? [],
                CreatedAt: report.CreatedAt
            );
        }

        // Supporting item mappers for OpenSnagSummary
        public static ProjectOpenSnagSummaryDto ToOpenSnagSummaryDto(this Snag snag)
        {
            return new ProjectOpenSnagSummaryDto(
                Id: snag.Id,
                Title: snag.Title,
                Location: snag.Location,
                Severity: snag.Severity,
                Status: snag.Status,
                AssignedToId: snag.AssignedToId,
                AssignedToName: snag.AssignedTo?.FullName,
                DueDate: snag.DueDate,
                PhotoUrl: snag.PhotoUrl,
                CreatedAt: snag.CreatedAt
            );
        }

        //Safe progress calculation (returns 0% when a project has 0 tasks)
        private static (int TotalTasks, int DoneTasks, double ProgressPercent) CalculateTaskProgress(
            ICollection<ProjectTask>? tasks)
        {
            if (tasks is null || tasks.Count == 0)
            {
                return (0, 0, 0.0);
            }
            int total = tasks.Count;
            int done = tasks.Count(t => t.Status == TaskStatus.Done);
            double percent = Math.Round((double)done / total * 100, 1);
            return (total, done, percent);
        }

        // Ensure DateTime is strictly UTC for Npgsql timestamptz
        private static DateTime EnsureUtc(DateTime dateTime)
        {
            return dateTime.Kind switch
            {
                DateTimeKind.Utc => dateTime,
                DateTimeKind.Local => dateTime.ToUniversalTime(),
                _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
            };
        }
    }
}
