import { useEffect, useState } from 'react';
import { ApiError } from './ApiError';
import type { HttpClient } from './httpClient';

type Result<T> =
  | { status: 'ready'; data: T }
  | { status: 'error'; code?: number; detail?: string };
type Read<T> = Result<T> | { status: 'loading' };

export function useApiRead<T>(http: HttpClient, path: string | null) {
  const [attempt, setAttempt] = useState(0);
  const [snapshot, setSnapshot] = useState<{
    http: HttpClient;
    path: string;
    attempt: number;
    result: Result<T>;
  } | null>(null);

  useEffect(() => {
    if (!path) return;
    const controller = new AbortController();
    function publish(result: Result<T>) {
      if (!controller.signal.aborted && path) setSnapshot({ http, path, attempt, result });
    }

    void http.request<T>(path, { signal: controller.signal }).then(
      (data) => publish({ status: 'ready', data }),
      (error: unknown) => publish({
        status: 'error',
        code: error instanceof ApiError ? error.status : undefined,
        detail: error instanceof ApiError ? error.detail : undefined,
      }),
    );
    return () => controller.abort();
  }, [http, path, attempt]);

  const result: Read<T> =
    snapshot?.path === path && snapshot.http === http && snapshot.attempt === attempt
      ? snapshot.result
      : { status: 'loading' };

  return { result, retry: () => setAttempt((value) => value + 1) };
}
