import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { apiErrorInterceptor } from './core/api-error.interceptor';

/**
 * Application-wide providers. The app is zoneless (the Angular 21+ default): change detection is driven
 * by signals, so no zone.js is loaded.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withFetch(), withInterceptors([apiErrorInterceptor])),
  ],
};
