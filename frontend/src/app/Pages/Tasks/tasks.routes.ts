import { Routes } from '@angular/router';
import { roleGuard } from '../../Core/Guards/role-guard';

export const taskRoutes: Routes = [
    {
        path: 'my',
        canActivate: [roleGuard],
        data: { roles: ['Site Engineer'] },
        loadComponent: () => import('./my-tasks/my-tasks').then((m) => m.MyTasks),
    },
    { path: ':taskId', title: 'Task', data: { back: '/' }, loadComponent: () => import('./task-detail/task-detail').then((m) => m.TaskDetail) },
];