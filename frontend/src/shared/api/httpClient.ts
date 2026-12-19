import { appConfig } from '../../config/app.config';
import { ApiError } from './ApiError';
import { readProblemDetails } from './problemDetails';

export type AuthTokens = { accessToken: string; userId: string; generation: number; expiresAt: number };
type TokenProvider = () => AuthTokens | null;
type RefreshHandler = () => Promise<boolean>;

export type HttpClient = {
  request<T>(path: string, init?: RequestInit, retryUnauthorized?: boolean): Promise<T>;
};

export function createHttpClient(tokenProvider: TokenProvider, refresh: RefreshHandler): HttpClient {
  async function request<T>(path: string, init: RequestInit = {}, retryUnauthorized = true): Promise<T> {
    const controller = new AbortController();
    const cancel = () => controller.abort();
    if (init.signal?.aborted) cancel();
    init.signal?.addEventListener('abort', cancel, { once: true });
    const timeoutId = window.setTimeout(() => controller.abort(), appConfig.apiTimeoutMs);
    const headers = new Headers(init.headers);
    headers.set('Accept', 'application/json');
    if (init.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json');
    const token = tokenProvider();
    if (token) headers.set('Authorization', `Bearer ${token.accessToken}`);

    try {
      if (token && retryUnauthorized && Date.now() >= token.expiresAt) {
        if (await refresh() && !controller.signal.aborted && tokenProvider()?.generation === token.generation) {
          return request<T>(path, init, false);
        }
        throw new ApiError('Sesja wygasła.', 'http', 401);
      }

      const response = await fetch(`${appConfig.apiBaseUrl}${path}`, { ...init, headers, signal: controller.signal });
      if (response.status === 401 && retryUnauthorized && token && !controller.signal.aborted) {
        const current = tokenProvider();
        if (current?.generation === token.generation && (current !== token || await refresh())) {
          if (!controller.signal.aborted && tokenProvider()?.generation === token.generation) {
            return request<T>(path, init, false);
          }
        }
      }
      if (!response.ok) {
        const problem = await readProblemDetails(response);
        throw new ApiError(
          problem.title || 'Żądanie nie powiodło się.',
          'http',
          response.status,
          problem.errors,
          problem.detail,
        );
      }
      if (response.status === 204) return undefined as T;
      const body = await response.text();
      return body ? (JSON.parse(body) as T) : (undefined as T);
    } catch (error) {
      if (error instanceof ApiError) throw error;
      if (init.signal?.aborted) throw new ApiError('Anulowano żądanie.', 'cancelled');
      if (error instanceof DOMException && error.name === 'AbortError') {
        throw new ApiError('Przekroczono czas oczekiwania.', 'timeout');
      }
      throw new ApiError('Nie można połączyć się z serwerem.', 'network');
    } finally {
      init.signal?.removeEventListener('abort', cancel);
      window.clearTimeout(timeoutId);
    }
  }

  return { request };
}
