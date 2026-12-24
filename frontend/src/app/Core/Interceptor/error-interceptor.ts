import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../Services/auth-service';
import { ToastService } from '../Services/toast-service';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith(environment.apiUrl + '/')) {
    return next(req);
  }

  const toast = inject(ToastService);
  const auth = inject(AuthService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401 && !req.url.toLowerCase().includes('/auth/login')) {
        toast.error('Your session has expired. Please sign in again.');
        auth.logout();
      } else if (error.status === 403) {
        toast.error('You do not have permission to do this.');
      } else if (error.status >= 500) {
        toast.error('Something went wrong on the server. Please try again.');
      }
      return throwError(() => error);
    }),
  );
};