import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../../features/auth/model/useAuth';

export function PublicOnlyRoute() {
  const { status } = useAuth();
  return status === 'authenticated' ? <Navigate to="/timeline" replace /> : <Outlet />;
}
