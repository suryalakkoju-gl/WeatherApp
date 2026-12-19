import { HttpClient } from '@angular/common/http';
import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { WeatherReport } from './weather.models';

/**
 * Base URL of the backend. Empty by default, which means "same origin":
 *  - during development the Angular dev server proxies /api to http://localhost:5080 (proxy.conf.json);
 *  - in the built app the API serves the UI itself, so relative URLs just work.
 * A different backend can be configured by providing this token in app.config.ts.
 */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => '',
});

/** Thin data-access service: knows the endpoint URL and the response type, nothing else. */
@Injectable({ providedIn: 'root' })
export class WeatherApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** Loads the weather report for every date in dates.txt. */
  getReport(): Observable<WeatherReport> {
    return this.http.get<WeatherReport>(`${this.baseUrl}/api/v1/weather`);
  }
}
