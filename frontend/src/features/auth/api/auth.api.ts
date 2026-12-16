import type { HttpClient } from '../../../shared/api/httpClient';
import type { AuthTokenResponse, AuthUser, Credentials } from './auth.contracts';

export function createAuthApi(http: HttpClient) {
  return {
    login: (credentials: Credentials) =>
      http.request<AuthTokenResponse>('/auth/login', { method: 'POST', body: JSON.stringify(credentials) }, false),
    register: (credentials: Credentials) =>
      http.request<void>('/auth/register', { method: 'POST', body: JSON.stringify(credentials) }, false),
    refresh: (refreshToken: string) =>
      http.request<AuthTokenResponse>('/auth/refresh', { method: 'POST', body: JSON.stringify({ refreshToken }) }, false),
    me: () => http.request<AuthUser>('/auth/me'),
    logout: () => http.request<void>('/auth/logout', { method: 'POST' }),
  };
}
