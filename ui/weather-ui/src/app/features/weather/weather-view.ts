import { SortColumn, SortState, WeatherFilter, WeatherItem, hasWeather } from '../../core/weather.models';

/**
 * Pure functions for filtering and sorting. Keeping them outside the components means they can be
 * unit tested without TestBed and reused by any component.
 */

/** Applies the date range, minimum temperature and "show problems" filters. */
export function filterItems(items: readonly WeatherItem[], filter: WeatherFilter): WeatherItem[] {
  return items.filter((item) => {
    if (!filter.showProblems && !hasWeather(item)) {
      return false;
    }

    // ISO yyyy-MM-dd strings compare correctly as plain strings.
    if (filter.from && (!item.date || item.date < filter.from)) {
      return false;
    }
    if (filter.to && (!item.date || item.date > filter.to)) {
      return false;
    }

    if (filter.minTemperature !== null) {
      if (item.minTemperature === null || item.minTemperature < filter.minTemperature) {
        return false;
      }
    }

    return true;
  });
}

/**
 * Sorts by the chosen column. Rows without a value (invalid dates, missing data) always go last,
 * whatever the direction, so they never hide the interesting rows. Returns a new array.
 */
export function sortItems(items: readonly WeatherItem[], sort: SortState): WeatherItem[] {
  const factor = sort.direction === 'asc' ? 1 : -1;

  return [...items].sort((a, b) => {
    const left = valueOf(a, sort.column);
    const right = valueOf(b, sort.column);

    if (left === null && right === null) return 0;
    if (left === null) return 1;
    if (right === null) return -1;

    if (left < right) return -1 * factor;
    if (left > right) return 1 * factor;
    return 0;
  });
}

/** Clicking the active column flips the direction; clicking another column sorts it ascending. */
export function nextSort(current: SortState, column: SortColumn): SortState {
  if (current.column === column) {
    return { column, direction: current.direction === 'asc' ? 'desc' : 'asc' };
  }
  return { column, direction: 'asc' };
}

function valueOf(item: WeatherItem, column: SortColumn): string | number | null {
  switch (column) {
    case 'date':
      return item.date;
    case 'minTemperature':
      return item.minTemperature;
    case 'maxTemperature':
      return item.maxTemperature;
    case 'precipitation':
      return item.precipitation;
  }
}
