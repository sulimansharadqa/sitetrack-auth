import { Routes } from '@angular/router';

export const snagRoutes: Routes = [
  { path: '', loadComponent: () => import('./snag-list/snag-list').then((m) => m.SnagList) },
  { path: 'new', loadComponent: () => import('./snag-form/snag-form').then((m) => m.SnagForm) },
  { path: ':snagId', loadComponent: () => import('./snag-detail/snag-detail').then((m) => m.SnagDetail) },
];
