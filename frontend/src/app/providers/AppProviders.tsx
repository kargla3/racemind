import type { PropsWithChildren } from 'react';
import { BrowserRouter } from 'react-router-dom';
import { AuthProvider } from '../../features/auth/model/AuthProvider';

export function AppProviders({ children }: PropsWithChildren) {
  return <BrowserRouter><AuthProvider>{children}</AuthProvider></BrowserRouter>;
}
