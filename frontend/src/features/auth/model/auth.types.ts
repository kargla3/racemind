import type { AuthUser } from '../api/auth.contracts';
import type { HttpClient } from '../../../shared/api/httpClient';

export type AuthStatus = 'loading' | 'anonymous' | 'authenticated';
export type AuthContextValue = {
  status: AuthStatus;
  user: AuthUser | null;
  http: HttpClient;
  login(email: string, password: string): Promise<void>;
  register(email: string, password: string): Promise<void>;
  logout(): Promise<void>;
};
