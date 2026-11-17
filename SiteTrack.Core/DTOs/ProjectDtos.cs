using SiteTrack.Core.Enums;

namespace SiteTrack.Core.DTOs
{
    public record CreateProjectDtos(
        string Name,
        string Code,
        string ClientName,
        string Location,
        DateTime StartDate,
        DateTime PlannedEndDate,
        decimal Budget,
        string? CoverPhotoUrl
        );

    public record UpdateProjectDtos(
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
        // Summary card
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
        // Full details page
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

    // Query parameters for pagination, search, filtering, and sorting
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
