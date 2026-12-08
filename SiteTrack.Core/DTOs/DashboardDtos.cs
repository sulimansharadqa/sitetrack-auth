namespace SiteTrack.Core.DTOs
{
    public record DashboardKpisDto(
        int ActiveProjectsCount,
        int OverdueTasksCount,
        int OpenSnagsCount,
        double AverageProgressPercent
    );

    public record WeeklyTaskVelocityPointDto(
        DateTime WeekStart,
        string WeekLabel,
        int CompletedCount
    );

    public record ProjectSnagsBySeverityDto(
        int ProjectId,
        string ProjectName,
        int Minor,
        int Major,
        int Critical
    );

    public record DashboardChartsDto(
        IReadOnlyList<WeeklyTaskVelocityPointDto> WeeklyTaskVelocity,
        IReadOnlyList<ProjectSnagsBySeverityDto> OpenSnagsBySeverity
    );
}
