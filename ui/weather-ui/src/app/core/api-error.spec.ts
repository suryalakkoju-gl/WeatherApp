import { HttpErrorResponse } from '@angular/common/http';
import { toApiError } from './api-error';

describe('toApiError', () => {
  it('explains that the backend is not reachable when status is 0', () => {
    const error = toApiError(new HttpErrorResponse({ status: 0 }));
    expect(error.status).toBe(0);
    expect(error.message).toContain('Cannot reach the weather API');
  });

  it('uses ProblemDetails title, detail and traceId from the backend', () => {
    const error = toApiError(
      new HttpErrorResponse({
        status: 500,
        error: { title: 'The input dates could not be read.', detail: 'File not found.', traceId: 'abc' },
      }),
    );
    expect(error.message).toBe('The input dates could not be read. File not found.');
    expect(error.traceId).toBe('abc');
  });

  it('falls back to a generic message for other errors', () => {
    const error = toApiError(new HttpErrorResponse({ status: 502, statusText: 'Bad Gateway' }));
    expect(error.message).toBe('The weather API returned an error (HTTP 502 Bad Gateway).');
  });
});
