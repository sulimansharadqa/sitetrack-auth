import { Routes } from '@angular/router';
import { provideCharts, withDefaultRegisterables } from 'ng2-charts';
import { roleGuard } from '../../Core/Guards/role-guard';

export const dashboardRoutes: Routes = [
  {
    path: '',
    canActivate: [roleGuard],
    data: { roles: ['Admin', 'Project Manager'] },
    providers: [provideCharts(withDefaultRegisterables())],
    loadComponent: () => import('./dashboard/dashboard').then((m) => m.Dashboard),
  },
];
