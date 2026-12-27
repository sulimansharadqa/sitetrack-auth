import { Routes } from '@angular/router';
import { roleGuard } from '../../Core/Guards/role-guard';
import { ProjectLayout } from '../../Layout/project-layout/project-layout';

const managers = { canActivate: [roleGuard], data: { roles: ['Admin', 'Project Manager'] } };
const form = () => import('./project-form/project-form').then((m) => m.ProjectForm);

export const projectRoutes: Routes = [
    { path: '', loadComponent: () => import('./project-list/project-list').then((m) => m.ProjectList) },
    { path: 'new', ...managers, loadComponent: form },
    { path: ':projectId/edit', ...managers, loadComponent: form },
    {
        path: ':projectId',
        component: ProjectLayout,
        children: [
            { path: '', pathMatch: 'full', redirectTo: 'overview' },
            { path: 'overview', loadComponent: () => import('./project-overview/project-overview').then((m) => m.ProjectOverview) },
            { path: 'tasks', loadComponent: () => import('../Tasks/task-list/task-list').then((m) => m.TaskList) },
            { path: 'board', loadComponent: () => import('../Tasks/task-board/task-board').then((m) => m.TaskBoard) },
            { path: 'timeline', title: 'Schedule', data: { back: '/projects' }, loadComponent: () => import('../Tasks/task-timeline/task-timeline').then((m) => m.TaskTimeline) },
            { path: 'documents', title: 'Documents', data: { back: '/projects' }, loadComponent: () => import('./documents/documents').then((m) => m.Documents) },
            { path: 'daily-reports', loadChildren: () => import('../DailyReports/daily-reports.routes').then((m) => m.dailyReportRoutes) },
            { path: 'snags', loadChildren: () => import('../Snags/snags.routes').then((m) => m.snagRoutes) },
            { path: 'members', loadChildren: () => import('./members.routes').then((m) => m.memberRoutes) },
        ],
    },
];