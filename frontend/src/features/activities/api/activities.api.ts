import type { HttpClient } from '../../../shared/api/httpClient';
import type { ActivityPage } from './activities.contracts';

export function listRuns(http: HttpClient, cursor: string | null, signal: AbortSignal) {
  const params = new URLSearchParams({ limit: '20', runningOnly: 'true' });
  if (cursor) params.set('cursor', cursor);
  return http.request<ActivityPage>(`/activities?${params}`, { signal });
}

export function listRunsInRange(
  http: HttpClient,
  from: string,
  toExclusive: string,
  cursor: string | null,
  signal: AbortSignal,
) {
  const params = new URLSearchParams({
    from,
    toExclusive,
    limit: '100',
    runningOnly: 'true',
  });
  if (cursor) params.set('cursor', cursor);
  return http.request<ActivityPage>(`/activities?${params}`, { signal });
}
