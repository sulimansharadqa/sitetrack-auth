import { Routes } from '@angular/router';

export const memberRoutes: Routes = [
  { path: '', loadComponent: () => import('./members/members').then((m) => m.Members) },
];