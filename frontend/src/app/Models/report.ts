export interface ReportDto {
    id: number;
    projectId: number;
    projectName: string;
    authorId: number;
    authorName: string;
    authorPhotoUrl: string | null;
    reportDate: string;
    weather: string;
    workersCount: number;
    workDone: string;
    problems: string | null;
    photoUrls: string[];
    createdAt: string;
}

export interface TodayReportStatus {
    projectId: number;
    projectName: string;
    submitted: boolean;
    reportId: number | null;
}