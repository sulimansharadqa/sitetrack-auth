import { Routes } from '@angular/router';

export const notificationRoutes: Routes = [
  { path: '', loadComponent: () => import('./notifications/notifications').then((m) => m.Notifications) },
];
