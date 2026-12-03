import { Observable, catchError, of, switchMap, take, takeWhile, timer } from 'rxjs';

export interface PollOptions {
  intervalMs?: number;
  maxAttempts?: number;
}

/**
 * Polls `request` until `done(value)` is true or attempts run out.
 * Errors are swallowed per attempt (emitted as null) so a flaky backend just means "not yet".
 */
export function pollUntil<T>(
  request: () => Observable<T>,
  done: (value: T | null) => boolean,
  { intervalMs = 1500, maxAttempts = 20 }: PollOptions = {},
): Observable<T | null> {
  return timer(0, intervalMs).pipe(
    take(maxAttempts),
    switchMap(() => request().pipe(catchError(() => of(null)))),
    takeWhile((value) => !done(value), true),
  );
}
