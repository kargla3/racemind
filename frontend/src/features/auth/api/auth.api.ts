import type { HttpClient } from '../../../shared/api/httpClient';
import type { AuthTokenResponse, AuthUser, Credentials } from './auth.contracts';

const browserSession = { 'X-RaceMind-Session': 'browser' };
const browserRequest = { method: 'POST', headers: browserSession, credentials: 'same-origin' } as const;

export function createAuthApi(http: HttpClient) {
  return {
    login: (credentials: Credentials) =>
      http.request<AuthTokenResponse>('/auth/login', { ...browserRequest, body: JSON.stringify(credentials) }, false),
    register: (credentials: Credentials) =>
      http.request<void>('/auth/register', { method: 'POST', body: JSON.stringify(credentials) }, false),
    refresh: () => http.request<AuthTokenResponse>('/auth/refresh', {
      ...browserRequest,
      body: '{}',
    }, false),
    me: () => http.request<AuthUser>('/auth/me'),
    logout: () => http.request<void>('/auth/logout', browserRequest),
  };
}
