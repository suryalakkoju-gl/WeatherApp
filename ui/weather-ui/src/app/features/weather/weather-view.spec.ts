import { DEFAULT_FILTER, WeatherItem } from '../../core/weather.models';
import { filterItems, nextSort, sortItems } from './weather-view';

function item(partial: Partial<WeatherItem>): WeatherItem {
  return {
    rawInput: partial.date ?? 'x',
    date: null,
    minTemperature: null,
    maxTemperature: null,
    precipitation: null,
    temperatureUnit: '°C',
    precipitationUnit: 'mm',
    status: 'success',
    message: null,
    ...partial,
  };
}

const feb = item({ date: '2021-02-27', minTemperature: 5, maxTemperature: 15, precipitation: 0 });
const jun = item({ date: '2022-06-02', minTemperature: 24, maxTemperature: 34, precipitation: 3.2 });
const jul = item({ date: '2020-07-13', minTemperature: 28, maxTemperature: 38, precipitation: 0, status: 'cached' });
const invalid = item({ rawInput: 'April 31, 2022', status: 'invalidDate', message: 'bad' });
const all = [feb, jun, jul, invalid];

describe('sortItems', () => {
  it('sorts by date ascending with invalid dates last', () => {
    expect(sortItems(all, { column: 'date', direction: 'asc' })).toEqual([jul, feb, jun, invalid]);
  });

  it('sorts by max temperature descending and still keeps missing values last', () => {
    expect(sortItems(all, { column: 'maxTemperature', direction: 'desc' })).toEqual([jul, jun, feb, invalid]);
  });

  it('does not mutate the input array', () => {
    const copy = [...all];
    sortItems(all, { column: 'minTemperature', direction: 'desc' });
    expect(all).toEqual(copy);
  });
});

describe('filterItems', () => {
  it('returns everything with the default filter', () => {
    expect(filterItems(all, DEFAULT_FILTER)).toEqual(all);
  });

  it('filters by an inclusive date range and drops rows without a date', () => {
    const result = filterItems(all, { ...DEFAULT_FILTER, from: '2021-01-01', to: '2022-06-02' });
    expect(result).toEqual([feb, jun]);
  });

  it('filters by minimum temperature', () => {
    expect(filterItems(all, { ...DEFAULT_FILTER, minTemperature: 20 })).toEqual([jun, jul]);
  });

  it('can hide rows with problems', () => {
    expect(filterItems(all, { ...DEFAULT_FILTER, showProblems: false })).toEqual([feb, jun, jul]);
  });
});

describe('nextSort', () => {
  it('flips direction when the same column is clicked', () => {
    expect(nextSort({ column: 'date', direction: 'asc' }, 'date')).toEqual({ column: 'date', direction: 'desc' });
  });

  it('starts ascending when a new column is clicked', () => {
    expect(nextSort({ column: 'date', direction: 'desc' }, 'precipitation')).toEqual({
      column: 'precipitation',
      direction: 'asc',
    });
  });
});
