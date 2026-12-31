import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { guestGuard } from '../../Core/Guards/guest-guard';
import { AuthService } from '../../Core/Services/auth-service';

export const authRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canActivate: [
      () => {
        const auth = inject(AuthService);
        return inject(Router).createUrlTree([auth.isLoggedIn() ? auth.homeUrl() : '/login']);
      },
    ],
    children: [],
  },
  { path: 'login', canActivate: [guestGuard], loadComponent: () => import('./login/login').then((m) => m.Login) },
  { path: 'register', canActivate: [guestGuard], loadComponent: () => import('./register/register').then((m) => m.Register) },
  { path: 'forgot-password', canActivate: [guestGuard], loadComponent: () => import('./forgot-password/forgot-password').then((m) => m.ForgotPassword) },
  { path: 'reset-password', loadComponent: () => import('./reset-password/reset-password').then((m) => m.ResetPassword) },
];