import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { DEFAULT_FILTER, WeatherFilter } from '../../core/weather.models';

/**
 * Presentational filter bar. It receives the current filter and emits a new filter object on every change
 * (immutable updates), so the parent's computed() view recalculates automatically.
 */
@Component({
  selector: 'app-weather-filters',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form class="filters" (submit)="$event.preventDefault()" aria-label="Filter weather rows">
      <label>
        From
        <input type="date" [value]="filter().from ?? ''" (input)="update({ from: valueOf($event) || null })" />
      </label>
      <label>
        To
        <input type="date" [value]="filter().to ?? ''" (input)="update({ to: valueOf($event) || null })" />
      </label>
      <label>
        Min temp ≥
        <input
          type="number"
          step="0.5"
          placeholder="any"
          [value]="filter().minTemperature ?? ''"
          (input)="update({ minTemperature: toNumber(valueOf($event)) })"
        />
      </label>
      <label class="checkbox">
        <input type="checkbox" [checked]="filter().showProblems" (change)="update({ showProblems: checkedOf($event) })" />
        Show rows with problems
      </label>
      <button type="button" class="link-button" (click)="filterChange.emit(defaults)">Clear filters</button>
    </form>
  `,
  styles: `
    .filters {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem 1.25rem;
      align-items: flex-end;
      margin-bottom: 1rem;
    }
    label {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
      font-size: 0.85rem;
      color: var(--text-muted);
    }
    label.checkbox {
      flex-direction: row;
      align-items: center;
      gap: 0.4rem;
    }
    input[type='date'],
    input[type='number'] {
      padding: 0.35rem 0.5rem;
      border: 1px solid var(--border);
      border-radius: 6px;
      font: inherit;
      color: var(--text);
      background: var(--surface);
    }
    input[type='number'] {
      width: 7rem;
    }
  `,
})
export class WeatherFilters {
  readonly filter = input.required<WeatherFilter>();
  readonly filterChange = output<WeatherFilter>();

  protected readonly defaults = DEFAULT_FILTER;

  protected update(change: Partial<WeatherFilter>): void {
    this.filterChange.emit({ ...this.filter(), ...change });
  }

  protected valueOf(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  protected checkedOf(event: Event): boolean {
    return (event.target as HTMLInputElement).checked;
  }

  /** Empty or non-numeric input means "no minimum". */
  protected toNumber(value: string): number | null {
    if (value.trim() === '') return null;
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : null;
  }
}
