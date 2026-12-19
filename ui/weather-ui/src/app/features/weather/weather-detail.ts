import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { WeatherItem } from '../../core/weather.models';
import { STATUS_LABELS, statusTone } from './status-label';

/** Details panel for the selected row (the "click a row to show details" interaction). */
@Component({
  selector: 'app-weather-detail',
  imports: [DecimalPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let row = item();
    <aside class="detail" aria-live="polite" aria-label="Selected date details">
      <header>
        <h2>{{ row.date ?? row.rawInput }}</h2>
        <button type="button" class="link-button" (click)="closed.emit()" aria-label="Close details">Close ✕</button>
      </header>
      <dl>
        <dt>Input line</dt>
        <dd><code>{{ row.rawInput }}</code></dd>

        <dt>Normalized date</dt>
        <dd>{{ row.date ?? '—' }}</dd>

        <dt>Status</dt>
        <dd><span class="badge badge--{{ tone(row.status) }}">{{ labels[row.status] }}</span></dd>

        @if (row.minTemperature !== null || row.maxTemperature !== null) {
          <dt>Temperature range</dt>
          <dd>
            {{ row.minTemperature !== null ? (row.minTemperature | number: '1.1-1') : '—' }}
            to
            {{ row.maxTemperature !== null ? (row.maxTemperature | number: '1.1-1') : '—' }}
            {{ row.temperatureUnit }}
            @if (row.minTemperature !== null && row.maxTemperature !== null) {
              <span class="muted">(spread {{ row.maxTemperature - row.minTemperature | number: '1.1-1' }})</span>
            }
          </dd>
        }

        @if (row.precipitation !== null) {
          <dt>Precipitation</dt>
          <dd>{{ row.precipitation | number: '1.1-1' }} {{ row.precipitationUnit }}</dd>
        }

        @if (row.message) {
          <dt>Message</dt>
          <dd class="message">{{ row.message }}</dd>
        }
      </dl>
    </aside>
  `,
  styles: `
    .detail {
      border: 1px solid var(--border);
      border-radius: 10px;
      padding: 1rem 1.25rem;
      background: var(--surface);
    }
    header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 1rem;
    }
    h2 {
      margin: 0;
      font-size: 1.1rem;
    }
    dl {
      display: grid;
      grid-template-columns: max-content 1fr;
      gap: 0.5rem 1rem;
      margin: 1rem 0 0;
    }
    dt {
      color: var(--text-muted);
    }
    dd {
      margin: 0;
    }
    .message {
      white-space: pre-wrap;
      word-break: break-word;
    }
    .muted {
      color: var(--text-muted);
    }
    .badge {
      display: inline-block;
      padding: 0.1rem 0.55rem;
      border-radius: 999px;
      font-size: 0.8rem;
      font-weight: 600;
    }
    .badge--ok { background: var(--ok-bg); color: var(--ok-fg); }
    .badge--warn { background: var(--warn-bg); color: var(--warn-fg); }
    .badge--error { background: var(--error-bg); color: var(--error-fg); }
  `,
})
export class WeatherDetail {
  readonly item = input.required<WeatherItem>();
  readonly closed = output<void>();

  protected readonly labels = STATUS_LABELS;
  protected readonly tone = statusTone;
}
