import { Routes } from '@angular/router';
import { roleGuard } from '../../Core/Guards/role-guard';

export const dailyReportRoutes: Routes = [
  { path: '', title: 'Daily reports', data: { back: '/projects' }, loadComponent: () => import('./report-list/report-list').then((m) => m.ReportList) },
  {
    path: 'new',
    canActivate: [roleGuard],
    title: 'Daily report',
    data: { roles: ['Project Manager', 'Site Engineer'], back: '/projects/:projectId/daily-reports', noTabs: true },
    canDeactivate: [(form: { canLeave(): boolean | Promise<boolean> }) => form.canLeave()],
    loadComponent: () => import('./report-form/report-form').then((m) => m.ReportForm),
  },
  { path: ':reportId', title: 'Daily report', data: { back: '/projects/:projectId/daily-reports', noTabs: true }, loadComponent: () => import('./report-detail/report-detail').then((m) => m.ReportDetail) },
];