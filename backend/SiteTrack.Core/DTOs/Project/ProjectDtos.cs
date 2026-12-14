using SiteTrack.Core.Enums;

namespace SiteTrack.Core.DTOs
{
    public record CreateProjectDto(
        string Name,
        string Code,
        string ClientName,
        string Location,
        DateTime StartDate,
        DateTime PlannedEndDate,
        decimal Budget,
        string? CoverPhotoUrl,
        int? ManagerId = null
        );

    /// <summary>Payload to update an existing project.</summary>
    /// <param name="Name">Project name (3-200 chars).</param>
    /// <param name="ClientName">Client organization name (max 200 chars).</param>
    /// <param name="Location">Site location (max 250 chars).</param>
    /// <param name="StartDate">Project start date (UTC).</param>
    /// <param name="PlannedEndDate">Planned completion date (UTC, &gt;= StartDate).</param>
    /// <param name="Budget">Project budget (&gt;= 0, decimal 18,2).</param>
    /// <param name="CoverPhotoUrl">Optional cover photo URL returned by /api/projects/upload-cover.</param>
    /// <param name="Status">Accepted values: Planning, Active, OnHold, Completed (Completed makes project read-only).</param>
    public record UpdateProjectDto(
        string Name,
        string ClientName,
        string Location,
        DateTime StartDate,
        DateTime PlannedEndDate,
        decimal Budget,
        string? CoverPhotoUrl,
        ProjectStatus Status
        );

    // DTO for the paginated project list & cards
    // ProgressPercent = totalTasks == 0 ? 0 : Math.Round((double)doneTasks / totalTasks * 100, 1)
    public record ProjectListItemDto(
        int Id,
        string Name,
        string Code,
        string ClientName,
        string Location,
        DateTime StartDate,
        DateTime PlannedEndDate,
        decimal Budget,
        string? CoverPhotoUrl,
        ProjectStatus Status,
        int ManagerId,
        string ManagerName,
        int TotalTasksCount,
        int DoneTasksCount,
        double ProgressPercent
    );

    // Full project overview page (Details + Members + Progress % + Latest Daily Reports + Open Snags)
    public record ProjectDetailDto(
        int Id,
        string Name,
        string Code,
        string ClientName,
        string Location,
        DateTime StartDate,
        DateTime PlannedEndDate,
        decimal Budget,
        string? CoverPhotoUrl,
        ProjectStatus Status,
        int ManagerId,
        string ManagerName,
        int TotalTasksCount,
        int DoneTasksCount,
        double ProgressPercent,
        List<ProjectMemberSummaryDto> Members,
        List<ProjectDailyReportSummaryDto> LatestDailyReports,
        List<ProjectOpenSnagSummaryDto> OpenSnags
    );

    // Supporting summary records for (Project Detail Overview)
    public record ProjectMemberSummaryDto(
        int UserId,
        string FullName,
        string Email,
        string JobTitle,
        string? PhotoUrl,
        string ProjectRole,
        DateTime JoinedAt
    );

    public record ProjectDailyReportSummaryDto(
        int Id,
        DateOnly ReportDate,
        int AuthorId,
        string AuthorName,
        string Weather,
        int WorkersCount,
        string WorkDone,
        string? Problems,
        List<string> PhotoUrls,
        DateTime CreatedAt
    );

    public record ProjectOpenSnagSummaryDto(
        int Id,
        string Title,
        string Location,
        SnagSeverity Severity,
        SnagStatus Status,
        int? AssignedToId,
        string? AssignedToName,
        DateTime? DueDate,
        string PhotoUrl,
        DateTime CreatedAt
    );

    /// <summary>Payload to change a project's status.</summary>
    /// <param name="Status">Accepted values: Planning, Active, OnHold, Completed (Completed makes project read-only).</param>
    public record ChangeProjectStatusDto(ProjectStatus Status);

    /// <summary>Query parameters for project list pagination, search, filtering, and sorting.</summary>
    /// <param name="Page">1-based page number (default 1).</param>
    /// <param name="PageSize">Items per page (1-100, default 10).</param>
    /// <param name="Search">Case-insensitive search by project Name or Code.</param>
    /// <param name="Status">Filter by status: Planning, Active, OnHold, or Completed.</param>
    /// <param name="ManagerId">Filter by Project Manager user ID.</param>
    /// <param name="SortBy">Accepted values: endDate (default) or progress.</param>
    /// <param name="SortDesc">Set true for descending sort order.</param>
    public record ProjectQueryParameters(
        int Page = 1,
        int PageSize = 10,
        string? Search = null,
        ProjectStatus? Status = null,
        int? ManagerId = null,
        string? SortBy = "endDate",
        bool SortDesc = false
    );
}
