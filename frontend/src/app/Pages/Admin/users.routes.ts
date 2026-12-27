import { Routes } from '@angular/router';
import { roleGuard } from '../../Core/Guards/role-guard';

export const usersRoutes: Routes = [
  {
    path: '',
    canActivate: [roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () => import('./users/users').then((m) => m.Users),
  },
];