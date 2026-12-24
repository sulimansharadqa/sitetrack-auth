import { Routes } from '@angular/router';

export const routes: Routes = [
    { path: '', loadChildren: () => import('./Pages/Auth/auth.routes').then((m) => m.authRoutes) },
    { path: 'dashboard', loadChildren: () => import('./Pages/Dashboard/dashboard.routes').then((m) => m.dashboardRoutes) },
    { path: 'tasks', loadChildren: () => import('./Pages/Tasks/tasks.routes').then((m) => m.taskRoutes) },
    { path: 'projects', loadChildren: () => import('./Pages/Projects/projects.routes').then((m) => m.projectRoutes) },
    { path: 'notifications', loadChildren: () => import('./Pages/Notifications/notifications.routes').then((m) => m.notificationRoutes) },
    { path: 'profile', loadChildren: () => import('./Pages/Profile/profile.routes').then((m) => m.profileRoutes) },
    { path: 'admin/users', loadChildren: () => import('./Pages/Admin/users.routes').then((m) => m.usersRoutes) },
    { path: 'admin/jobs', loadChildren: () => import('./Pages/Admin/jobs.routes').then((m) => m.jobsRoutes) },
    { path: 'admin', loadChildren: () => import('./Pages/Admin/audit.routes').then((m) => m.auditRoutes) },
];