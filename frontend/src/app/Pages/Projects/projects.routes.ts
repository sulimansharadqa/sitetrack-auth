import { Routes } from '@angular/router';
import { ProjectLayout } from '../../Layout/project-layout/project-layout';

export const projectRoutes: Routes = [
    {
        path: ':projectId',
        component: ProjectLayout,
        children: [
            { path: '', pathMatch: 'full', redirectTo: 'overview' },
            { path: 'daily-reports', loadChildren: () => import('../DailyReports/daily-reports.routes').then((m) => m.dailyReportRoutes) },
            { path: 'snags', loadChildren: () => import('../Snags/snags.routes').then((m) => m.snagRoutes) },
            { path: 'members', loadChildren: () => import('./members.routes').then((m) => m.memberRoutes) },
        ],
    },
];