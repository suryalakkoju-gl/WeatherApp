import { WeatherStatus } from '../../core/weather.models';

/** Readable labels for each backend status. */
export const STATUS_LABELS: Record<WeatherStatus, string> = {
  success: 'Fetched',
  cached: 'Cached',
  invalidDate: 'Invalid date',
  noData: 'No data',
  apiError: 'API error',
};

/** CSS modifier used for the coloured status badge. */
export function statusTone(status: WeatherStatus): 'ok' | 'warn' | 'error' {
  switch (status) {
    case 'success':
    case 'cached':
      return 'ok';
    case 'noData':
      return 'warn';
    case 'invalidDate':
    case 'apiError':
      return 'error';
  }
}
