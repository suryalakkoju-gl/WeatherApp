import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { toApiError } from './api-error';

/**
 * Functional HTTP interceptor: one central place that turns HTTP failures
 * (network down, 500 ProblemDetails, unexpected status) into an ApiError with a readable message.
 * Components never need to inspect HttpErrorResponse themselves.
 */
export const apiErrorInterceptor: HttpInterceptorFn = (req, next) =>
  next(req).pipe(
    catchError((error: unknown) =>
      throwError(() => (error instanceof HttpErrorResponse ? toApiError(error) : error)),
    ),
  );
