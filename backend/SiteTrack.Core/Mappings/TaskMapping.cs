using SiteTrack.Core.Common;
using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using TaskStatus = SiteTrack.Core.Enums.TaskStatus;

namespace SiteTrack.Core.Mappings
{
    public static class TaskMapping
    {
        // Maps CreateTaskDto -> ProjectTask entity (Status is always initialized to ToDo)
        public static ProjectTask ToEntity(this CreateTaskDto dto, int projectId)
        {
            return new ProjectTask
            {
                ProjectId = projectId,
                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim() ?? string.Empty,
                Phase = dto.Phase.Trim(),
                AssigneeId = dto.AssigneeId,
                Priority = dto.Priority,
                Status = TaskStatus.ToDo,
                StartDate = EnsureUtc(dto.StartDate),
                DueDate = EnsureUtc(dto.DueDate),
                CompletedAt = null,
                ReturnReason = null
            };
        }

        // Applies UpdateTaskDto changes to an existing entity without touching Status or ProjectId
        public static void UpdateFromDto(this ProjectTask task, UpdateTaskDto dto)
        {
            task.Title = dto.Title.Trim();
            task.Description = dto.Description?.Trim() ?? string.Empty;
            task.Phase = dto.Phase.Trim();
            task.AssigneeId = dto.AssigneeId;
            task.Priority = dto.Priority;
            task.StartDate = EnsureUtc(dto.StartDate);
            task.DueDate = EnsureUtc(dto.DueDate);
        }

        // Maps ProjectTask -> TaskResponseDto with computed IsOverdue
        public static TaskResponseDto ToResponseDto(this ProjectTask task)
        {
            var isOverdue = task.DueDate < SiteTime.OverdueBefore() && task.Status != TaskStatus.Done;
            return new TaskResponseDto(
                Id: task.Id,
                ProjectId: task.ProjectId,
                ProjectName: task.Project?.Name ?? string.Empty,
                Title: task.Title,
                Description: task.Description,
                Phase: task.Phase,
                AssigneeId: task.AssigneeId,
                AssigneeName: task.Assignee?.FullName ?? string.Empty,
                AssigneePhotoUrl: task.Assignee?.PhotoUrl,
                Priority: task.Priority,
                Status: task.Status,
                StartDate: task.StartDate,
                DueDate: task.DueDate,
                CompletedAt: task.CompletedAt,
                ReturnReason: task.ReturnReason,
                IsOverdue: isOverdue,
                CommentsCount: task.Comments?.Count ?? 0
            );
        }

        // Safe conversion to UTC DateTime for PostgreSQL Npgsql compatibility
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
