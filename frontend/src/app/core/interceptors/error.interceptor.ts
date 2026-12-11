import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { ApiProblemDetails } from '../models/leave.models';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401 && !req.url.includes('/auth/login')) {
        authService.logout(true);
      }

      const message = extractErrorMessage(error);
      return throwError(() => new Error(message));
    })
  );
};

function extractErrorMessage(error: HttpErrorResponse): string {
  if (error.status === 0) {
    return 'Unable to reach LeaveEase API. Ensure the backend server is running.';
  }

  const body = error.error as ApiProblemDetails | string | null;
  if (body && typeof body === 'object') {
    if (body.errors) {
      const firstKey = Object.keys(body.errors)[0];
      if (firstKey && body.errors[firstKey]?.length) {
        return body.errors[firstKey][0];
      }
    }
    if (body.detail) {
      return body.detail;
    }
    if (body.title) {
      return body.title;
    }
  }

  if (typeof body === 'string' && body.trim().length > 0) {
    return body;
  }

  if (error.status === 403) {
    return 'Access denied: you do not have permission for this action.';
  }

  return error.message || 'An unexpected error occurred.';
}
