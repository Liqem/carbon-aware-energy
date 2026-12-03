import { HttpErrorResponse } from '@angular/common/http';

/**
 * Turns anything thrown by an API call into a sentence a user can act on.
 *
 * The API reports problems as RFC 9457 ProblemDetails, whose `detail` field is already written for
 * people, so we show it as is. We never show raw status codes or stack traces.
 */
export function problemMessage(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0) {
      return 'Cannot reach the server. Check your connection and try again.';
    }
    const body = err.error;
    if (body && typeof body === 'object' && typeof body.detail === 'string' && body.detail) {
      return body.detail;
    }
  }
  return 'Something went wrong. Please try again.';
}
