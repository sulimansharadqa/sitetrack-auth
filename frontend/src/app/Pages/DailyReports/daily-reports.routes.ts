import { Routes } from '@angular/router';
import { roleGuard } from '../../Core/Guards/role-guard';

export const dailyReportRoutes: Routes = [
  { path: '', loadComponent: () => import('./report-list/report-list').then((m) => m.ReportList) },
  {
    path: 'new',
    canActivate: [roleGuard],
    data: { roles: ['Project Manager', 'Site Engineer'] },
    loadComponent: () => import('./report-form/report-form').then((m) => m.ReportForm),
  },
  { path: ':reportId', loadComponent: () => import('./report-detail/report-detail').then((m) => m.ReportDetail) },
];