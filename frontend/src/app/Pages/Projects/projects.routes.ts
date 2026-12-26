import { Routes } from '@angular/router';
import { roleGuard } from '../../Core/Guards/role-guard';
import { ProjectLayout } from '../../Layout/project-layout/project-layout';

const managers = { canActivate: [roleGuard], data: { roles: ['Admin', 'Project Manager'] } };
const form = () => import('./project-form/project-form').then((m) => m.ProjectForm);

export const projectRoutes: Routes = [
    { path: '', loadComponent: () => import('./project-list/project-list').then((m) => m.ProjectList) },
    { path: 'new', title: 'New project', ...managers, data: { ...managers.data, back: '/projects' }, loadComponent: form },
    { path: ':projectId/edit', title: 'Edit project', ...managers, data: { ...managers.data, back: '/projects/:projectId' }, loadComponent: form },
    {
        path: ':projectId',
        component: ProjectLayout,
        data: { back: '/projects' },
        children: [
            { path: '', pathMatch: 'full', redirectTo: 'overview' },
            { path: 'overview', title: 'Overview', loadComponent: () => import('./project-overview/project-overview').then((m) => m.ProjectOverview) },
            { path: 'daily-reports', title: 'Daily reports', loadChildren: () => import('../DailyReports/daily-reports.routes').then((m) => m.dailyReportRoutes) },
            { path: 'snags', title: 'Snags', loadChildren: () => import('../Snags/snags.routes').then((m) => m.snagRoutes) },
            { path: 'members', title: 'Members', loadChildren: () => import('./members.routes').then((m) => m.memberRoutes) },
        ],
    },
];