import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../../features/auth/model/useAuth';
import { useGarminConnection } from '../../features/garmin';
import { Alert, Button, Card } from '../../shared/ui';
import { AuthLayout } from '../layouts/AuthLayout';
import styles from './RequireGarminConnection.module.css';

type Props = { setup?: boolean };

export function RequireGarminConnection({ setup = false }: Props) {
  const { status, reload } = useGarminConnection();
  const { logout } = useAuth();

  if (status === 'loading') {
    return (
      <AuthLayout>
        <div className={styles.loader} role="status" aria-label="Sprawdzanie statusu Garmin">
          <span className={styles.spinner} aria-hidden="true" />
        </div>
      </AuthLayout>
    );
  }

  if (status === 'error') {
    return (
      <AuthLayout>
        <Card>
          <Alert>Nie udało się sprawdzić statusu klucza Garmin.</Alert>
          <Button type="button" onClick={reload}>Sprawdź ponownie</Button>
          <Button type="button" variant="ghost" onClick={() => void logout()}>
            Wyloguj
          </Button>
        </Card>
      </AuthLayout>
    );
  }

  if (status === 'missing' && !setup) return <Navigate to="/garmin/setup" replace />;
  if (status === 'present' && setup) return <Navigate to="/timeline" replace />;

  return <Outlet />;
}
