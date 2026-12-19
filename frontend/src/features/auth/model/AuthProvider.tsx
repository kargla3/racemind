import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { PropsWithChildren } from 'react';
import { ApiError } from '../../../shared/api/ApiError';
import { createHttpClient } from '../../../shared/api/httpClient';
import { Alert, Button, Card } from '../../../shared/ui';
import { createAuthApi } from '../api/auth.api';
import type { AuthUser } from '../api/auth.contracts';
import type { AuthContextValue } from './auth.types';
import { sessionManager } from './sessionManager';
import styles from './AuthProvider.module.css';

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: PropsWithChildren) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [status, setStatus] = useState<AuthContextValue['status']>('anonymous');
  const [restoreStatus, setRestoreStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [restoreAttempt, setRestoreAttempt] = useState(0);
  const [logoutError, setLogoutError] = useState(false);
  const unauthenticatedHttp = useMemo(() => createHttpClient(() => null, async () => false), []);
  const unauthenticatedApi = useMemo(() => createAuthApi(unauthenticatedHttp), [unauthenticatedHttp]);

  const clearSession = useCallback(() => {
    sessionManager.clear();
    setUser(null);
    setStatus('anonymous');
  }, []);

  const refresh = useCallback(() => {
    const pending = sessionManager.getRefreshPromise();
    if (pending) return pending;

    const generation = sessionManager.getGeneration();
    const promise = (async () => {
      try {
        const response = await unauthenticatedApi.refresh();
        if (!sessionManager.isCurrent(generation)) return false;
        const current = sessionManager.getTokens();
        if (current && current.userId !== response.userId) {
          clearSession();
          setRestoreStatus('loading');
          setRestoreAttempt((attempt) => attempt + 1);
          return false;
        }
        sessionManager.set(response);
        return true;
      } catch (error) {
        if (!sessionManager.isCurrent(generation)) return false;
        if (error instanceof ApiError && error.status === 401) {
          clearSession();
          return false;
        }
        throw error;
      } finally {
        if (sessionManager.isCurrent(generation)) sessionManager.setRefreshPromise(null);
      }
    })();
    sessionManager.setRefreshPromise(promise);
    return promise;
  }, [clearSession, unauthenticatedApi]);

  const http = useMemo(() => createHttpClient(sessionManager.getTokens, refresh), [refresh]);
  const api = useMemo(() => createAuthApi(http), [http]);

  useEffect(() => {
    let active = true;
    async function restore() {
      try {
        if (await refresh() && active) {
          const nextUser = await api.me();
          if (!active) return;
          setUser(nextUser);
          setStatus('authenticated');
        }
        if (active) setRestoreStatus('ready');
      } catch (error) {
        if (!active) return;
        if (error instanceof ApiError && error.status === 401) {
          clearSession();
          setRestoreStatus('ready');
        } else {
          setRestoreStatus('error');
        }
      }
    }

    void restore();
    return () => {
      active = false;
    };
  }, [api, clearSession, refresh, restoreAttempt]);

  const login = useCallback(async (email: string, password: string) => {
    const generation = sessionManager.begin();
    setStatus('loading');
    try {
      const response = await unauthenticatedApi.login({ email, password });
      if (!sessionManager.isCurrent(generation)) return;
      sessionManager.set(response);
      const nextUser = await api.me();
      if (!sessionManager.isCurrent(generation)) return;
      setUser(nextUser);
      setStatus('authenticated');
    } catch (error) {
      if (sessionManager.isCurrent(generation)) clearSession();
      throw error;
    }
  }, [api, clearSession, unauthenticatedApi]);

  const register = useCallback(async (email: string, password: string) => {
    await unauthenticatedApi.register({ email, password });
  }, [unauthenticatedApi]);

  const logout = useCallback(async () => {
    setLogoutError(false);
    try {
      await api.logout();
      clearSession();
    } catch {
      if (sessionManager.getTokens()) setLogoutError(true);
    }
  }, [api, clearSession]);

  const value = useMemo(
    () => ({ status, user, http, login, register, logout }),
    [status, user, http, login, register, logout],
  );

  if (restoreStatus !== 'ready') {
    return (
      <main className="layout-container">
        {restoreStatus === 'loading' ? (
          <div className={styles.restoreLoader} role="status" aria-label="Przywracanie sesji">
            <span className={styles.spinner} aria-hidden="true" />
          </div>
        ) : (
          <Card>
            <Alert>Nie udało się przywrócić sesji. Sprawdź połączenie z serwerem.</Alert>
            <Button
              onClick={() => {
                setRestoreStatus('loading');
                setRestoreAttempt((attempt) => attempt + 1);
              }}
            >
              Spróbuj ponownie
            </Button>
            <Button
              variant="ghost"
              onClick={() => {
                clearSession();
                setRestoreStatus('ready');
              }}
            >
              Przejdź do logowania
            </Button>
          </Card>
        )}
      </main>
    );
  }

  return (
    <AuthContext.Provider value={value}>
      {logoutError && <Alert>Nie udało się wylogować. Spróbuj ponownie.</Alert>}
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth musi być użyty wewnątrz AuthProvider.');
  return context;
}
