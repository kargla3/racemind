import type { AuthUser } from '../api/auth.contracts';

export type AuthStatus = 'loading' | 'anonymous' | 'authenticated';
export type AuthContextValue = {
  status: AuthStatus;
  user: AuthUser | null;
  login(email: string, password: string): Promise<void>;
  register(email: string, password: string): Promise<void>;
  logout(): Promise<void>;
};
