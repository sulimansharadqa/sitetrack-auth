using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SiteTrack.Core.Service
{
    public interface ITaskService
    {
        Task<List<TaskResponseDto>> GetByProjectAsync(
            int projectId,
            TaskFilterDto filters,
            int currentUserId,
            string currentUserRole);

        Task<List<TaskResponseDto>> GetMyTasksAsync(int currentUserId);

        Task<TaskResponseDto> GetByIdAsync(
            int id,
            int currentUserId,
            string currentUserRole);

        Task<TaskResponseDto> CreateAsync(
            int projectId,
            CreateTaskDto dto,
            int currentUserId,
            string currentUserRole);

        Task UpdateAsync(
            int id,
            UpdateTaskDto dto,
            int currentUserId,
            string currentUserRole);

        // Task lifecycle state machine transitions
        Task TransitionAsync(
            int id,
            TaskTransitionRequestDto transition,
            int currentUserId,
            string currentUserRole);

        Task DeleteAsync(
            int id,
            int currentUserId,
            string currentUserRole);
    }
}
