import { Routes } from '@angular/router';
import { authGuard } from './Core/Guards/auth-guard';
import { MainLayout } from './Layout/main-layout/main-layout';

export const routes: Routes = [
    // login and the home redirect have no layout
    { path: '', loadChildren: () => import('./Pages/Auth/auth.routes').then((m) => m.authRoutes) },
    {
        path: '',
        component: MainLayout,
        canActivate: [authGuard],
        children: [
            { path: 'dashboard', title: 'Dashboard', loadChildren: () => import('./Pages/Dashboard/dashboard.routes').then((m) => m.dashboardRoutes) },
            { path: 'tasks', title: 'My tasks', loadChildren: () => import('./Pages/Tasks/tasks.routes').then((m) => m.taskRoutes) },
            { path: 'projects', title: 'Projects', loadChildren: () => import('./Pages/Projects/projects.routes').then((m) => m.projectRoutes) },
            { path: 'notifications', title: 'Notifications', loadChildren: () => import('./Pages/Notifications/notifications.routes').then((m) => m.notificationRoutes) },
            { path: 'profile', title: 'Profile', loadChildren: () => import('./Pages/Profile/profile.routes').then((m) => m.profileRoutes) },
            { path: 'admin/users', title: 'Users', loadChildren: () => import('./Pages/Admin/users.routes').then((m) => m.usersRoutes) },
            { path: 'admin/jobs', title: 'Jobs', loadChildren: () => import('./Pages/Admin/jobs.routes').then((m) => m.jobsRoutes) },
            { path: 'admin', title: 'Audit log', loadChildren: () => import('./Pages/Admin/audit.routes').then((m) => m.auditRoutes) },
            { path: '403', title: 'Not allowed', loadComponent: () => import('./Pages/Errors/forbidden/forbidden').then((m) => m.Forbidden) },
            { path: '**', title: 'Not found', loadComponent: () => import('./Pages/Errors/not-found/not-found').then((m) => m.NotFound) },
        ],
    },
];