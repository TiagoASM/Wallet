import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { DevUser } from './dev-user';

/** TEMPORARY: adds X-User-Id to API calls. Becomes a bearer-token interceptor with Keycloak. */
export const devUserInterceptor: HttpInterceptorFn = (request, next) => {
  const userId = inject(DevUser).userId();

  if (!request.url.startsWith('/api/') || !userId) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { 'X-User-Id': userId } }));
};
