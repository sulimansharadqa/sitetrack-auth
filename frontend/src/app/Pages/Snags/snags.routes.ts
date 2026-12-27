import { Routes } from '@angular/router';

export const snagRoutes: Routes = [
  {
    path: '',
    title: 'Snags',
    data: { back: '/projects' },
    loadComponent: () => import('./snag-list/snag-list').then((m) => m.SnagList),
  },
  {
    path: 'new',
    title: 'Log snag',
    data: { back: '/projects/:projectId/snags' },
    loadComponent: () => import('./snag-form/snag-form').then((m) => m.SnagForm),
  },
  {
    path: ':snagId',
    title: 'Snag',
    data: { back: '/projects/:projectId/snags' },
    loadComponent: () => import('./snag-detail/snag-detail').then((m) => m.SnagDetail),
  },
];
