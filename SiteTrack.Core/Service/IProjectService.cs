using SiteTrack.Core.DTOs;
using SiteTrack.Core.Entities;
using SiteTrack.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;
using static System.Collections.Specialized.BitVector32;

namespace SiteTrack.Core.Service
{
    public interface IProjectService
    {
        // Paginated, filtered, and sorted project list
        Task<PageResult<ProjectListItemDto>> GetPageAsync(
            ProjectQueryParameters parameters,
            int currentUserId,
            string currentUserRole);

        // Full project overview with non-member 403 guard
        Task<ProjectDetailDto> GetByIdAsync(
            int id,
            int currentUserId,
            string currentUserRole);

        // Project creation + unique Code check + auto-add Project Manager to members
        Task<ProjectDetailDto> CreateAsync(
            CreateProjectDto dto,
            int currentUserId);

        // Edit project details + Completed read only guard
        Task UpdateAsync(
            int id,
            UpdateProjectDto dto,
            int currentUserId,
            string currentUserRole);

        // Change project status (Planning, Active, OnHold, Completed)
        Task ChangeStatusAsync(
            int id,
            ProjectStatus newStatus,
            int currentUserId,
            string currentUserRole);

        // Delete project (Admin only)
        Task DeleteAsync(
            int id,
            string currentUserRole);

        // Helper: Throws 403 Forbidden if user is not Admin, Manager, or assigned ProjectMember
        Task EnsureMemberOrAdminAsync(
            int projectId,
            int currentUserId,
            string currentUserRole);

        // Helper: Throws 400 BadRequest if project status is Completed
        Task EnsureProjectNotCompletedAsync(int projectId);

        // Cover photo upload integration (<= 2 MB)
        Task<string> UploadCoverPhotoAsync(
            Stream stream,
            string fileName,
            long length);
    }
}
