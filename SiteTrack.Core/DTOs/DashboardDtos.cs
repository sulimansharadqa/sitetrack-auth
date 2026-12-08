namespace SiteTrack.Core.DTOs
{
    public record DashboardKpisDto(
        int ActiveProjectsCount,
        int OverdueTasksCount,
        int OpenSnagsCount,
        double AverageProgressPercent
    );
}
