import type { HttpClient } from '../../../shared/api/httpClient';
import type { GarminConnectionStatus } from './garmin.contracts';

const connectionPath = '/garmin/connection';

export function getGarminConnection(http: HttpClient, signal: AbortSignal) {
  return http.request<GarminConnectionStatus>(connectionPath, { signal });
}

export function saveGarminApiKey(http: HttpClient, apiKey: string) {
  return http.request<GarminConnectionStatus>(connectionPath, {
    method: 'PUT',
    body: JSON.stringify({ apiKey }),
  });
}
