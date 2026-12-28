import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { Session } from './session';

const UNAUTHORIZED = 401;
const TIME_ZONE = Intl.DateTimeFormat().resolvedOptions().timeZone;

/** Tells the server which day it is for the user, and leaves the app when the sign-in has run out. */
export const requestInterceptor: HttpInterceptorFn = (request, next) => {
  const session = inject(Session);
  const router = inject(Router);
  return next(request.clone({ setHeaders: { 'X-Time-Zone': TIME_ZONE } })).pipe(
    catchError((error: unknown) => {
      const isExpired = error instanceof HttpErrorResponse && error.status === UNAUTHORIZED;
      if (isExpired && session.current()) {
        session.expire();
        void router.navigate(['/sign-in'], { queryParams: { next: router.url } });
      }
      return throwError(() => error);
    }),
  );
};
