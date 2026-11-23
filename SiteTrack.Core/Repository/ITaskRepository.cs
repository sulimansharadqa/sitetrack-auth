using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Repository
{
    public interface ITaskRepository
    {
        // List & Kanban board columns (with filters: assigneeId, phase, status, overdueOnly)
        Task<List<ProjectTask>> GetByProjectAsync(int projectId, TaskFilterDto filters);

        // Across all projects for the assigned engineer, sorted by DueDate ascending
        Task<List<ProjectTask>> GetMyTasksAsync(int engineerId);

        // Single task lookup with Project, Assignee, and Comments loaded
        Task<ProjectTask?> GetByIdAsync(int id);

        Task<ProjectTask> CreateAsync(ProjectTask projectTask);
        Task UpdateAsync(ProjectTask projectTask);
        Task<bool> DeleteAsync(int id);
    }
}
