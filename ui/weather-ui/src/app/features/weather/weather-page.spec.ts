import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { apiErrorInterceptor } from '../../core/api-error.interceptor';
import { WeatherReport } from '../../core/weather.models';
import { WeatherPage } from './weather-page';

const REPORT: WeatherReport = {
  location: { name: 'Dallas, TX', latitude: 32.78, longitude: -96.8 },
  generatedAtUtc: '2026-12-18T12:00:00Z',
  summary: { total: 3, succeeded: 2, failed: 1 },
  items: [
    { rawInput: '02/27/2021', date: '2021-02-27', minTemperature: 5.1, maxTemperature: 15.2, precipitation: 0, temperatureUnit: '°C', precipitationUnit: 'mm', status: 'success', message: null },
    { rawInput: 'June 2, 2022', date: '2022-06-02', minTemperature: 24, maxTemperature: 34.5, precipitation: 3.2, temperatureUnit: '°C', precipitationUnit: 'mm', status: 'cached', message: null },
    { rawInput: 'April 31, 2022', date: null, minTemperature: null, maxTemperature: null, precipitation: null, temperatureUnit: null, precipitationUnit: null, status: 'invalidDate', message: 'Not a valid date.' },
  ],
};

describe('WeatherPage', () => {
  let fixture: ComponentFixture<WeatherPage>;
  let http: HttpTestingController;
  let el: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [WeatherPage],
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(WeatherPage);
    http = TestBed.inject(HttpTestingController);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges(); // triggers ngOnInit → request starts
  });

  afterEach(() => http.verify());

  const rows = () => Array.from(el.querySelectorAll('tbody tr'));
  const firstCells = () => rows().map((r) => r.querySelector('td')?.textContent?.trim());

  it('shows a loading state while the request is in flight', async () => {
    await fixture.whenStable();
    expect(el.querySelector('[role="status"]')?.textContent).toContain('Loading weather data');

    http.expectOne('/api/v1/weather').flush(REPORT);
    await fixture.whenStable();
    expect(el.querySelector('[role="status"]')).toBeNull();
  });

  it('renders one row per item, including the invalid date', async () => {
    http.expectOne('/api/v1/weather').flush(REPORT);
    await fixture.whenStable();

    expect(rows().length).toBe(3);
    expect(firstCells()).toEqual(['2021-02-27', '2022-06-02', 'April 31, 2022']);
    expect(el.textContent).toContain('15.2 °C');
    expect(el.textContent).toContain('Invalid date');
    expect(el.textContent).toContain('2 of 3 dates loaded');
  });

  it('shows a clear error message when the API call fails, and can retry', async () => {
    http
      .expectOne('/api/v1/weather')
      .flush({ title: 'The input dates could not be read.', detail: 'File not found.' }, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();

    const alert = el.querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('Could not load weather data.');
    expect(alert?.textContent).toContain('The input dates could not be read. File not found.');

    (alert?.querySelector('button') as HTMLButtonElement).click();
    http.expectOne('/api/v1/weather').flush(REPORT);
    await fixture.whenStable();
    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(rows().length).toBe(3);
  });

  it('sorts by max temperature when its header is clicked', async () => {
    http.expectOne('/api/v1/weather').flush(REPORT);
    await fixture.whenStable();

    const maxHeader = Array.from(el.querySelectorAll('th button')).find((b) => b.textContent?.includes('Max temp')) as HTMLButtonElement;
    maxHeader.click(); // ascending
    maxHeader.click(); // descending
    await fixture.whenStable();

    expect(firstCells()).toEqual(['2022-06-02', '2021-02-27', 'April 31, 2022']);
  });

  it('opens the detail panel when a row is clicked', async () => {
    http.expectOne('/api/v1/weather').flush(REPORT);
    await fixture.whenStable();

    (rows()[2] as HTMLElement).click();
    await fixture.whenStable();

    const detail = el.querySelector('app-weather-detail');
    expect(detail?.textContent).toContain('April 31, 2022');
    expect(detail?.textContent).toContain('Not a valid date.');
  });
});
