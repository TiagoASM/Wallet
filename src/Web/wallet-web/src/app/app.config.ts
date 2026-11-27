import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { client as ledgerClient } from './api/ledger/client.gen';
import { provideHeyApiClient } from './api/ledger/client/client.gen';
import { routes } from './app.routes';
import { devUserInterceptor } from './core/auth/dev-user-interceptor';
import { apiErrorInterceptor } from './core/http/api-error-interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([devUserInterceptor, apiErrorInterceptor])),
    // The generated Ledger client sends its requests through Angular's HttpClient (and so the interceptors).
    provideHeyApiClient(ledgerClient),
  ],
};
