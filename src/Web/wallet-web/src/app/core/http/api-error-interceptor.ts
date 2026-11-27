import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import type { ProblemDetails } from '../../api/ledger';
import { Toasts } from '../toast/toasts';

/**
 * The single place where failed API calls are shown to the user, as a toast. The text is the ProblemDetails
 * `detail`, i.e. the business error description written in the backend (e.g. Ledger.ConcurrencyConflict already
 * says "Try again."). The error is passed on unchanged,
 * so callers still see that the call failed (e.g. to keep a form open), but they never display it themselves.
 */
export const apiErrorInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/')) {
    return next(request);
  }

  const toasts = inject(Toasts);
  return next(request).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        toasts.error(messageFor(error));
      }
      return throwError(() => error);
    }),
  );
};

function messageFor(error: HttpErrorResponse): string {
  if (error.status === 0) {
    return 'Cannot reach the server. Check your connection and that the services are running.';
  }

  const problem = (typeof error.error === 'object' && error.error !== null ? error.error : {}) as ProblemDetails;
  return problem.detail ?? problem.title ?? `Something went wrong (HTTP ${error.status}). Please try again.`;
}
