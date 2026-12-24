import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../Services/auth-service';

// Use in a route: canActivate: [roleGuard], data: { roles: ['Admin'] }
export const roleGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const roles = (route.data['roles'] ?? []) as string[];
  return roles.includes(auth.role() ?? '') ? true : inject(Router).createUrlTree(['/403']);
};