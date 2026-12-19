import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { ApiError } from '../../core/api-error';
import { WeatherApiService } from '../../core/weather-api.service';
import {
  DEFAULT_FILTER,
  DEFAULT_SORT,
  SortColumn,
  SortState,
  WeatherFilter,
  WeatherItem,
  WeatherReport,
} from '../../core/weather.models';
import { WeatherDetail } from './weather-detail';
import { WeatherFilters } from './weather-filters';
import { WeatherTable } from './weather-table';
import { filterItems, nextSort, sortItems } from './weather-view';

/**
 * Container ("smart") component: owns the page state and talks to the API service.
 * State is held in signals; the visible rows are a computed() of data + filter + sort, so any change
 * to one of them updates the table automatically (no manual change detection; the app is zoneless).
 */
@Component({
  selector: 'app-weather-page',
  imports: [DatePipe, WeatherTable, WeatherFilters, WeatherDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './weather-page.html',
  styleUrl: './weather-page.css',
})
export class WeatherPage implements OnInit {
  private readonly api = inject(WeatherApiService);
  private readonly destroyRef = inject(DestroyRef);

  // ---- State --------------------------------------------------------------------
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly report = signal<WeatherReport | null>(null);
  protected readonly filter = signal<WeatherFilter>(DEFAULT_FILTER);
  protected readonly sort = signal<SortState>(DEFAULT_SORT);
  protected readonly selected = signal<WeatherItem | null>(null);

  // ---- Derived state ------------------------------------------------------------
  /** Rows after filtering and sorting. Recomputed only when report, filter or sort change. */
  protected readonly visibleItems = computed(() => {
    const items = this.report()?.items ?? [];
    return sortItems(filterItems(items, this.filter()), this.sort());
  });

  protected readonly hiddenCount = computed(
    () => (this.report()?.items.length ?? 0) - this.visibleItems().length,
  );

  ngOnInit(): void {
    this.load();
  }

  /** Loads (or reloads) the report. Shows the loading state and a clear message on failure. */
  load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.api
      .getReport()
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (report) => {
          this.report.set(report);
          this.selected.set(null);
        },
        error: (err: unknown) => {
          this.error.set(err instanceof ApiError ? err.message : 'Something went wrong while loading the weather data.');
        },
      });
  }

  protected onSort(column: SortColumn): void {
    this.sort.update((current) => nextSort(current, column));
  }

  protected onFilterChange(filter: WeatherFilter): void {
    this.filter.set(filter);
  }

  protected onSelect(item: WeatherItem): void {
    // Clicking the selected row again closes the panel.
    this.selected.update((current) => (current === item ? null : item));
  }
}
