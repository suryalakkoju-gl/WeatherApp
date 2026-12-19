/**
 * TypeScript mirror of the backend contract returned by GET /api/v1/weather
 * (see WeatherApp.Api/Contracts/WeatherReportResponse.cs).
 */

/** What happened for one line of dates.txt. Serialized by the API as camelCase strings. */
export type WeatherStatus = 'success' | 'cached' | 'invalidDate' | 'noData' | 'apiError';

export interface WeatherLocation {
  name: string;
  latitude: number;
  longitude: number;
}

export interface WeatherSummary {
  total: number;
  succeeded: number;
  failed: number;
}

/** One row: one per line of dates.txt, valid or not. */
export interface WeatherItem {
  rawInput: string;
  /** ISO yyyy-MM-dd, or null when the input line was not a valid date. */
  date: string | null;
  minTemperature: number | null;
  maxTemperature: number | null;
  precipitation: number | null;
  temperatureUnit: string | null;
  precipitationUnit: string | null;
  status: WeatherStatus;
  message: string | null;
}

export interface WeatherReport {
  location: WeatherLocation;
  generatedAtUtc: string;
  summary: WeatherSummary;
  items: WeatherItem[];
}

/** Columns the table can be sorted by. */
export type SortColumn = 'date' | 'minTemperature' | 'maxTemperature' | 'precipitation';

export interface SortState {
  column: SortColumn;
  direction: 'asc' | 'desc';
}

/** Client-side filter. Null means "no limit". */
export interface WeatherFilter {
  /** Inclusive lower bound, ISO yyyy-MM-dd. */
  from: string | null;
  /** Inclusive upper bound, ISO yyyy-MM-dd. */
  to: string | null;
  /** Only show rows whose minimum temperature is at least this value. */
  minTemperature: number | null;
  /** When false, rows without weather values (invalid date, no data, error) are hidden. */
  showProblems: boolean;
}

export const DEFAULT_FILTER: WeatherFilter = {
  from: null,
  to: null,
  minTemperature: null,
  showProblems: true,
};

export const DEFAULT_SORT: SortState = { column: 'date', direction: 'asc' };

/** True when the row has weather values (fetched now or loaded from the backend cache). */
export function hasWeather(item: WeatherItem): boolean {
  return item.status === 'success' || item.status === 'cached';
}
