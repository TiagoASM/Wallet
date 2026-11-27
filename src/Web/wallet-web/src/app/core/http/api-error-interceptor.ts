import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { TimeoutError, catchError, throwError, timeout } from 'rxjs';
import type { ProblemDetails } from '../../api/ledger';
import { Toasts } from '../toast/toasts';

/**
 * How long an API call may take before it is cancelled. A stopped service behind Aspire's endpoint proxy never
 * answers, so without this the UI would wait forever.
 */
export const apiTimeoutMs = 15_000;

/**
 * The single place where failed API calls are shown to the user, as a toast. The text is the ProblemDetails
 * `detail`, i.e. the business error description written in the backend (e.g. Ledger.ConcurrencyConflict already
 * says "Try again."). The error is passed on unchanged, so callers still see that the call failed (e.g. to keep
 * a form open), but they never display it themselves.
 */
export const apiErrorInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/')) {
    return next(request);
  }

  const toasts = inject(Toasts);
  return next(request).pipe(
    // Unsubscribing on timeout also aborts the browser request.
    timeout(apiTimeoutMs),
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        toasts.error(messageFor(error));
      } else if (error instanceof TimeoutError) {
        toasts.error('The server took too long to respond. Please try again.');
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
