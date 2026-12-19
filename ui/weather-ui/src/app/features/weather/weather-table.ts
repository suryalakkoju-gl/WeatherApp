import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SortColumn, SortState, WeatherItem } from '../../core/weather.models';
import { STATUS_LABELS, statusTone } from './status-label';

/**
 * Presentational component: renders rows and reports user intent (sort, select) through outputs.
 * It holds no state and calls no services, so it is trivial to test and reuse.
 */
@Component({
  selector: 'app-weather-table',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <table class="weather-table">
      <caption class="visually-hidden">Daily weather per date. Click a column header to sort, click a row for details.</caption>
      <thead>
        <tr>
          @for (column of columns; track column.key) {
            <th scope="col" [attr.aria-sort]="ariaSort(column.key)">
              <button type="button" class="sort-button" (click)="sortChange.emit(column.key)">
                {{ column.label }}
                <span class="sort-indicator" aria-hidden="true">{{ indicator(column.key) }}</span>
              </button>
            </th>
          }
          <th scope="col">Status</th>
        </tr>
      </thead>
      <tbody>
        @for (item of items(); track $index) {
          <tr
            tabindex="0"
            [class.selected]="item === selected()"
            [class.problem]="item.date === null || item.status === 'apiError' || item.status === 'noData'"
            (click)="rowSelect.emit(item)"
            (keydown.enter)="rowSelect.emit(item)"
          >
            <td>
              @if (item.date) {
                {{ item.date }}
              } @else {
                <span class="raw-input" title="Original input">{{ item.rawInput }}</span>
              }
            </td>
            <td class="num">{{ format(item.minTemperature, item.temperatureUnit) }}</td>
            <td class="num">{{ format(item.maxTemperature, item.temperatureUnit) }}</td>
            <td class="num">{{ format(item.precipitation, item.precipitationUnit) }}</td>
            <td>
              <span class="badge badge--{{ tone(item.status) }}">{{ labels[item.status] }}</span>
            </td>
          </tr>
        } @empty {
          <tr>
            <td colspan="5" class="empty">No dates match the current filters.</td>
          </tr>
        }
      </tbody>
    </table>
  `,
  styleUrl: './weather-table.css',
})
export class WeatherTable {
  /** Rows to show, already filtered and sorted by the parent. */
  readonly items = input.required<WeatherItem[]>();
  /** Current sort, used for the header arrows and aria-sort. */
  readonly sort = input.required<SortState>();
  /** The row whose details are open, if any. */
  readonly selected = input<WeatherItem | null>(null);

  /** Emitted when a column header is clicked. */
  readonly sortChange = output<SortColumn>();
  /** Emitted when a row is clicked or Enter is pressed on it. */
  readonly rowSelect = output<WeatherItem>();

  protected readonly labels = STATUS_LABELS;
  protected readonly tone = statusTone;

  protected readonly columns: { key: SortColumn; label: string }[] = [
    { key: 'date', label: 'Date' },
    { key: 'minTemperature', label: 'Min temp' },
    { key: 'maxTemperature', label: 'Max temp' },
    { key: 'precipitation', label: 'Precipitation' },
  ];

  private readonly decimal = new DecimalPipe('en-US');

  /** "12.3 °C", or an em dash when there is no value. */
  protected format(value: number | null, unit: string | null): string {
    if (value === null) {
      return '—';
    }
    const text = this.decimal.transform(value, '1.1-1') ?? String(value);
    return unit ? `${text} ${unit}` : text;
  }

  protected indicator(column: SortColumn): string {
    const sort = this.sort();
    if (sort.column !== column) return '↕';
    return sort.direction === 'asc' ? '▲' : '▼';
  }

  protected ariaSort(column: SortColumn): 'ascending' | 'descending' | 'none' {
    const sort = this.sort();
    if (sort.column !== column) return 'none';
    return sort.direction === 'asc' ? 'ascending' : 'descending';
  }
}
