import { ChangeDetectionStrategy, Component } from '@angular/core';
import { WeatherPage } from './features/weather/weather-page';

/** Application shell. There is a single screen, so no router is needed. */
@Component({
  selector: 'app-root',
  imports: [WeatherPage],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-weather-page />`,
})
export class App {}
