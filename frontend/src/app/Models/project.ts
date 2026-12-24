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
    latestDailyReports: { id: number; reportDate: string; authorName: string; workDone: string }[];
    openSnags: { id: number; title: string; severity: string; status: string }[];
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

export type UpdateProjectDto = Omit<CreateProjectDto, 'code' | 'managerId'>;

export interface ProjectQuery {
    page: number;
    pageSize: number;
    search: string;
    status: string;
    sortBy: string;
    sortDesc: boolean;
}