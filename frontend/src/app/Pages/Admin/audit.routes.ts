import { Routes } from '@angular/router';
import { roleGuard } from '../../Core/Guards/role-guard';

const adminOnly = { canActivate: [roleGuard], data: { roles: ['Admin'] } };

export const auditRoutes: Routes = [
  { path: 'audit-log', title: 'Audit log', ...adminOnly, loadComponent: () => import('./audit-log/audit-log').then((m) => m.AuditLog) },
  { path: 'task-comments', title: 'Task comments', ...adminOnly, loadComponent: () => import('./task-comments/task-comments').then((m) => m.TaskComments) },
];
