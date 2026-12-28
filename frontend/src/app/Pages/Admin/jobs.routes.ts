import { Routes } from '@angular/router';
import { roleGuard } from '../../Core/Guards/role-guard';

export const jobsRoutes: Routes = [
  {
    path: '',
    canActivate: [roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () => import('./jobs/jobs').then((m) => m.Jobs),
  },
];
