import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../../features/auth/model/useAuth';
import { GarminConnectionProvider } from '../../features/garmin';

export function RequireAuth() {
  const { status, user } = useAuth();
  const location = useLocation();

  if (status === 'loading') return <p role="status">Sprawdzanie sesji…</p>;
  if (status !== 'authenticated' || !user) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }

  return (
    <GarminConnectionProvider key={user.id}>
      <Outlet />
    </GarminConnectionProvider>
  );
}
