import { createContext, useCallback, useContext, useMemo, useState } from 'react';
import type { PropsWithChildren } from 'react';
import { createHttpClient } from '../../../shared/api/httpClient';
import { createAuthApi } from '../api/auth.api';
import type { AuthTokenResponse, AuthUser } from '../api/auth.contracts';
import { sessionManager } from './sessionManager';
import type { AuthContextValue } from './auth.types';

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: PropsWithChildren) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [status, setStatus] = useState<AuthContextValue['status']>('anonymous');
  const unauthenticatedHttp = useMemo(() => createHttpClient(() => null, async () => false), []);
  const unauthenticatedApi = useMemo(() => createAuthApi(unauthenticatedHttp), [unauthenticatedHttp]);
  const refresh = useCallback(async () => {
    const current = sessionManager.getTokens();
    if (!current) return false;
    const pending = sessionManager.getRefreshPromise();
    if (pending) return pending;
    const promise = (async () => {
      try {
        const response = await unauthenticatedApi.refresh(current.refreshToken);
        sessionManager.set(response as AuthTokenResponse);
        return true;
      } catch {
        sessionManager.clear();
        setUser(null);
        setStatus('anonymous');
        return false;
      } finally {
        sessionManager.setRefreshPromise(null);
      }
    })();
    sessionManager.setRefreshPromise(promise);
    return promise;
  }, [unauthenticatedApi]);
  const http = useMemo(() => createHttpClient(sessionManager.getTokens, refresh), [refresh]);
  const api = useMemo(() => createAuthApi(http), [http]);

  const login = useCallback(async (email: string, password: string) => {
    const loginGeneration = sessionManager.begin();
    setStatus('loading');
    const response = await api.login({ email, password });
    if (!sessionManager.isCurrent(loginGeneration)) return;
    sessionManager.set(response);
    const nextUser = await api.me();
    if (!sessionManager.isCurrent(loginGeneration)) return;
    setUser(nextUser);
    setStatus('authenticated');
  }, [api]);

  const register = useCallback(async (email: string, password: string) => {
    await api.register({ email, password });
  }, [api]);

  const logout = useCallback(async () => {
    try {
      if (sessionManager.getTokens()) await api.logout();
    } finally {
      sessionManager.clear();
      setUser(null);
      setStatus('anonymous');
    }
  }, [api]);

  const value = useMemo(() => ({ status, user, login, register, logout }), [status, user, login, register, logout]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth musi być użyty wewnątrz AuthProvider.');
  return context;
}
