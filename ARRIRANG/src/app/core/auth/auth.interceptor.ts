import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api')) return next(request);

  const auth = inject(AuthService);
  const router = inject(Router);
  const send = (token: string | null) => next(request.clone({
    withCredentials: true,
    setHeaders: token ? { Authorization: `Bearer ${token}` } : {},
  }));
  const isAuthRequest = /\/auth\/(login|refresh|logout)$/.test(request.url);

  return send(auth.accessToken()).pipe(catchError((error: unknown) => {
    if (!(error instanceof HttpErrorResponse) || error.status !== 401 || isAuthRequest || !auth.accessToken()) {
      return throwError(() => error);
    }
    return auth.refresh().pipe(
      switchMap(response => response
        ? send(response.accessToken)
        : throwError(() => new Error('The refresh session is no longer valid.'))),
      catchError(refreshError => {
        auth.clearSession();
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
        return throwError(() => refreshError);
      }),
    );
  }));
};
