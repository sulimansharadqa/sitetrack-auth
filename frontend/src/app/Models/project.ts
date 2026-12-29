import { SnagSeverity, SnagStatus } from './snag';

export type ProjectStatus = 'Planning' | 'Active' | 'OnHold' | 'Completed';

export interface ProjectListItem {
    id: number;
    name: string;
    code: string;
    clientName: string;
    location: string;
    startDate: string;
    plannedEndDate: string;
    budget: number;
    coverPhotoUrl: string | null;
    status: ProjectStatus;
    managerId: number;
    managerName: string;
    totalTasksCount: number;
    doneTasksCount: number;
    progressPercent: number;
}

export interface ProjectDetail extends ProjectListItem {
    members: { userId: number; fullName: string; jobTitle: string; projectRole: string; photoUrl: string | null }[];
    latestDailyReports: { id: number; reportDate: string; authorName: string; workDone: string; problems: string | null }[];
    openSnags: {
        id: number;
        title: string;
        location: string;
        severity: SnagSeverity;
        status: SnagStatus;
        assignedToName: string | null;
        dueDate: string | null;
    }[];
}

export interface CreateProjectDto {
    name: string;
    code: string;
    clientName: string;
    location: string;
    startDate: string;
    plannedEndDate: string;
    budget: number;
    coverPhotoUrl: string | null;
    managerId: number | null;
}

export type UpdateProjectDto = Omit<CreateProjectDto, 'code' | 'managerId'> & {
    managerId?: number | null;
};

export interface ProjectQuery {
    page: number;
    pageSize: number;
    search: string;
    status: string;
    sortBy: string;
    sortDesc: boolean;
    managerId: number | null;
}