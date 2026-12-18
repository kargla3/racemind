import type { AuthTokenResponse } from '../api/auth.contracts';
import type { AuthTokens } from '../../../shared/api/httpClient';

let tokens: AuthTokens | null = null;
let generation = 0;
let refreshPromise: Promise<boolean> | null = null;

export const sessionManager = {
  getTokens: () => tokens,
  getGeneration: () => generation,
  begin: () => {
    refreshPromise = null;
    return ++generation;
  },
  isCurrent: (value: number) => value === generation,
  set: (response: AuthTokenResponse) => {
    tokens = {
      accessToken: response.accessToken,
      userId: response.userId,
      generation,
      expiresAt: Date.now() + response.expiresIn * 1000,
    };
  },
  clear: () => {
    generation++;
    tokens = null;
    refreshPromise = null;
  },
  getRefreshPromise: () => refreshPromise,
  setRefreshPromise: (value: Promise<boolean> | null) => {
    refreshPromise = value;
  },
};
