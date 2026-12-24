export interface DashboardKpis {
    activeProjectsCount: number;
    overdueTasksCount: number;
    openSnagsCount: number;
    averageProgressPercent: number;
}

export interface DashboardCharts {
    weeklyTaskVelocity: { weekStart: string; weekLabel: string; completedCount: number }[];
    openSnagsBySeverity: { projectId: number; projectName: string; minor: number; major: number; critical: number }[];
}