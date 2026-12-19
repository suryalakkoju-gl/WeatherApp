import { HttpErrorResponse } from '@angular/common/http';

/**
 * A UI-friendly error. The interceptor converts every failed HTTP call into this shape,
 * so components only ever deal with one error type and one readable message.
 */
export class ApiError extends Error {
  constructor(
    message: string,
    /** HTTP status code; 0 means the server could not be reached at all. */
    readonly status: number,
    /** Backend trace id from ProblemDetails, useful when matching a UI error to a server log. */
    readonly traceId?: string,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

/** Shape of an RFC 7807 ProblemDetails body returned by the backend. */
interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  traceId?: string;
}

/** Builds a clear message from any HttpErrorResponse. */
export function toApiError(error: HttpErrorResponse): ApiError {
  if (error.status === 0) {
    return new ApiError(
      'Cannot reach the weather API. Make sure the backend is running on http://localhost:5080.',
      0,
    );
  }

  const problem = isProblemDetails(error.error) ? error.error : undefined;
  if (problem?.title) {
    const message = problem.detail ? `${problem.title} ${problem.detail}` : problem.title;
    return new ApiError(message, error.status, problem.traceId);
  }

  // 502/503/504 without a ProblemDetails body come from a proxy in front of the API
  // (for example the Angular dev server when the backend is not running).
  if (error.status === 502 || error.status === 503 || error.status === 504) {
    return new ApiError(
      `The weather API is unavailable (HTTP ${error.status}). Make sure the backend is running on http://localhost:5080.`,
      error.status,
    );
  }

  return new ApiError(
    `The weather API returned an error (HTTP ${error.status}${error.statusText ? ' ' + error.statusText : ''}).`,
    error.status,
  );
}

function isProblemDetails(body: unknown): body is ProblemDetails {
  return typeof body === 'object' && body !== null && ('title' in body || 'detail' in body);
}
